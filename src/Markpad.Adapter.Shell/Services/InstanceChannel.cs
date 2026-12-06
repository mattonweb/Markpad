namespace Markpad.Adapter.Shell.Services;

using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Shell.Configuration;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Shell.Entities;

/// <summary>
/// Keeps Markpad to one process per user in each Windows session. The claim is a named mutex in the session's own
/// namespace, which Windows releases when the process ends, even by a crash. Requests travel over a named pipe whose
/// name carries the session, and which only the same user can open.
/// </summary>
internal sealed class InstanceChannel : IInstanceChannel
{
    /// <summary>
    /// How long a later process waits for the instance to accept its request.
    /// </summary>
    private const int ConnectMilliseconds = 5000;

    /// <summary>
    /// How long the instance waits before listening again after a request failed.
    /// </summary>
    private const int RetryMilliseconds = 200;

    /// <summary>
    /// The messages' JSON: camel-case names.
    /// </summary>
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    #region Private Fields

    /// <summary>
    /// Names the mutex and the pipe.
    /// </summary>
    private readonly ShellOptions _options;

    /// <summary>
    /// Lets the instance's window come to the front.
    /// </summary>
    private readonly INativeShell _shell;

    /// <summary>
    /// Stops listening when the channel is disposed.
    /// </summary>
    private readonly CancellationTokenSource _stop = new CancellationTokenSource();

    /// <summary>
    /// The claimed mutex, held until the channel is disposed; <see langword="null"/> until a claim succeeds.
    /// </summary>
    private Mutex? _claim;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="InstanceChannel"/> class.
    /// </summary>
    /// <param name="options">Names the mutex and the pipe.</param>
    /// <param name="shell">Lets the instance's window come to the front.</param>
    public InstanceChannel(ShellOptions options, INativeShell shell)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(shell);
        this._options = options;
        this._shell = shell;
    }

    #endregion

    #region Events

    /// <inheritdoc/>
    public event EventHandler<InstanceRequestEventArgs>? Requested;

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public bool TryClaim()
    {
        if (this._claim is not null)
        {
            return true;
        }

        Mutex mutex = new Mutex(initiallyOwned: false, @"Local\" + this._options.InstanceName.Value);
        if (!Acquire(mutex))
        {
            mutex.Dispose();
            return false;
        }

        this._claim = mutex;
        return true;
    }

    /// <inheritdoc/>
    public void Listen()
    {
        if (this._claim is null)
        {
            return;
        }

        CancellationToken stop = this._stop.Token;
        _ = Task.Run(() => this.ListenAsync(stop), stop);
    }

    /// <inheritdoc/>
    public bool Send(ImmutableArray<RequestedPath> paths)
    {
        InstanceMessage message = new InstanceMessage
        {
            Paths = paths.IsDefault ? [] : paths.Select(static path => (string?)path.Value).ToImmutableArray(),
        };
        try
        {
            using (NamedPipeClientStream client = new NamedPipeClientStream(
                ".",
                this.PipeName(),
                PipeDirection.Out,
                PipeOptions.CurrentUserOnly))
            {
                client.Connect(ConnectMilliseconds);
                this._shell.AllowForeground();
                client.Write(JsonSerializer.SerializeToUtf8Bytes(message, Json));
                client.Flush();
            }

            return true;
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this._stop.Cancel();
        this._stop.Dispose();
        this._claim?.Dispose();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Takes the mutex without waiting. A mutex its last owner left by ending, as after a crash, is taken too.
    /// </summary>
    /// <param name="mutex">The mutex.</param>
    /// <returns><see langword="true"/> when this process now owns it.</returns>
    private static bool Acquire(Mutex mutex)
    {
        try
        {
            return mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    /// <summary>
    /// Waits briefly after a failed request, or until listening stops.
    /// </summary>
    /// <param name="stop">Stops waiting.</param>
    /// <returns>A task that completes after the pause.</returns>
    private static async Task PauseAsync(CancellationToken stop)
    {
        try
        {
            await Task.Delay(RetryMilliseconds, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Listening stopped; the loop ends.
        }
    }

    /// <summary>
    /// Gets the pipe's name: the instance's name and the Windows session, since pipe names are shared across
    /// sessions while the mutex's namespace is not.
    /// </summary>
    /// <returns>The name.</returns>
    private string PipeName()
    {
        using (Process current = Process.GetCurrentProcess())
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"{this._options.InstanceName.Value}-{current.SessionId}");
        }
    }

    /// <summary>
    /// Answers one request after another until the channel is disposed. A sender that goes away mid-request is
    /// skipped; a pipe that cannot be created is tried again after a pause, rather than in a busy loop.
    /// </summary>
    /// <param name="stop">Stops listening.</param>
    /// <returns>A task that completes when listening stops.</returns>
    private async Task ListenAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await this.AcceptAsync(stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception) when (exception is IOException or JsonException)
            {
                // A request that broke off or was not Markpad's own is dropped; the next one is answered.
                await PauseAsync(stop).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Waits for one request, reads it, and raises <see cref="Requested"/>.
    /// </summary>
    /// <param name="stop">Stops waiting.</param>
    /// <returns>A task that completes when the request is handled.</returns>
    private async Task AcceptAsync(CancellationToken stop)
    {
        using (NamedPipeServerStream server = new NamedPipeServerStream(
            this.PipeName(),
            PipeDirection.In,
            1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
        {
            await server.WaitForConnectionAsync(stop).ConfigureAwait(false);
            InstanceMessage? message = await JsonSerializer
                .DeserializeAsync<InstanceMessage>(server, Json, stop)
                .ConfigureAwait(false);
            ImmutableArray<RequestedPath> paths = message is null || message.Paths.IsDefault
                ? []
                : message.Paths
                    .Where(static path => !string.IsNullOrWhiteSpace(path))
                    .Select(static path => new RequestedPath(path!))
                    .ToImmutableArray();
            this.Requested?.Invoke(this, new InstanceRequestEventArgs(paths));
        }
    }

    #endregion
}
