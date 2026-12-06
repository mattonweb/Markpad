namespace Markpad.Adapter.Shell.Configuration;

using Markpad.Adapter.Shell.Contracts;

/// <summary>
/// What the shell adapter needs from the host: the name its running instance answers to, and the program Windows
/// starts to open a file.
/// </summary>
public sealed record ShellOptions
{
    /// <summary>
    /// Gets the name of the instance: <c>Markpad</c> in the application, and a name of their own in tests, so a test
    /// never reaches a Markpad that is running.
    /// </summary>
    required public InstanceName InstanceName { get; init; }

    /// <summary>
    /// Gets the program that file associations start.
    /// </summary>
    required public ExecutablePath Executable { get; init; }
}
