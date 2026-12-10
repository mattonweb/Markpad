namespace Markpad.Application.Desktop.Services;

using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

/// <summary>
/// Logs Markpad's run: which version started on which system, the errors nothing else caught, and the quit (PRD
/// QUAL-4). An error on the window's thread that nothing caught reaches the process's handler too, so it is logged
/// once, there, as Markpad stops.
/// </summary>
internal sealed class RunLog
{
    /// <summary>
    /// The log.
    /// </summary>
    private readonly ILogger<RunLog> _logger;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RunLog"/> class.
    /// </summary>
    /// <param name="logger">The log.</param>
    public RunLog(ILogger<RunLog> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this._logger = logger;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the version Markpad was built as: the release's tag, such as <c>2026.1209.1</c>, without the commit the
    /// build adds after a <c>+</c>.
    /// </summary>
    public static string Version
    {
        get
        {
            string? version = typeof(RunLog).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return version?.Split('+')[0] ?? "unknown";
        }
    }

    /// <summary>
    /// Gets the system Markpad runs on, as a bug report names it: <c>Microsoft Windows 10.0.26300 (X64)</c>.
    /// </summary>
    public static string System => $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})";

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Logs the start, and from then on the errors nothing else caught.
    /// </summary>
    public void Start()
    {
        this._logger.LogInformation(
            "Markpad {Version} started on {System}, with {Runtime}.",
            Version,
            System,
            RuntimeInformation.FrameworkDescription);
        AppDomain.CurrentDomain.UnhandledException += this.OnUnhandledException;
        TaskScheduler.UnobservedTaskException += this.OnUnobservedTaskException;
    }

    /// <summary>
    /// Logs the quit.
    /// </summary>
    /// <param name="exitCode">The exit code.</param>
    public void Quit(int exitCode)
    {
        this._logger.LogInformation("Markpad quit with exit code {ExitCode}.", exitCode);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Logs an error nothing caught, which stops Markpad.
    /// </summary>
    /// <param name="sender">The app domain.</param>
    /// <param name="e">The error.</param>
    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        this._logger.LogCritical(
            e.ExceptionObject as Exception,
            "Markpad stopped on an error nothing caught: {Error}",
            e.ExceptionObject.GetType().FullName);
    }

    /// <summary>
    /// Logs an error in a task that nothing awaited, which Markpad survives.
    /// </summary>
    /// <param name="sender">The task.</param>
    /// <param name="e">The error.</param>
    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        this._logger.LogError(e.Exception, "A task failed and nothing awaited it.");
    }

    #endregion Private Methods
}
