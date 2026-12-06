namespace Markpad.Adapter.Shell.Contracts;

using System;
using System.Collections.Immutable;

/// <summary>
/// Keeps Markpad to one process per user in each Windows session (docs/SDD.md section 3): the first process claims
/// the instance and listens on a named pipe; a later one hands its files over the pipe and exits. The pipe accepts
/// only the same user.
/// </summary>
public interface IInstanceChannel : IDisposable
{
    /// <summary>
    /// Raised, on a thread-pool thread, for each request another process sends after <see cref="Listen"/>.
    /// </summary>
    event EventHandler<InstanceRequestEventArgs>? Requested;

    /// <summary>
    /// Claims the instance for this process. The claim lasts until the channel is disposed or the process ends, even
    /// by a crash.
    /// </summary>
    /// <returns><see langword="true"/> when this process is now the instance; <see langword="false"/> when another
    /// one already is.</returns>
    bool TryClaim();

    /// <summary>
    /// Starts answering other processes' requests, once this process has claimed the instance. A process that has
    /// not claimed it does not listen.
    /// </summary>
    void Listen();

    /// <summary>
    /// Hands files to the running instance, waiting a few seconds for it to answer. It lets the instance's window come
    /// to the front, which Windows allows only because this process was just started by the user.
    /// </summary>
    /// <param name="paths">The files, fully qualified; empty to bring the window to the front.</param>
    /// <returns><see langword="true"/> when the instance took the request.</returns>
    bool Send(ImmutableArray<RequestedPath> paths);
}
