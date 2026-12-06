namespace Markpad.Adapter.Settings.Contracts;

using System.Collections.Immutable;

/// <summary>
/// The settings read from <c>settings.json</c>, with the keys Markpad ignored (PRD UI-3).
/// </summary>
public sealed record SettingsLoad
{
    /// <summary>
    /// Gets the settings: the file's valid values, and the default for every other key.
    /// </summary>
    required public AppSettings Settings { get; init; }

    /// <summary>
    /// Gets the keys that were ignored, in the file's order.
    /// </summary>
    required public ImmutableArray<SettingsIssue> Issues { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file is there but is not a JSON object, so every setting has its default
    /// and Markpad will not write over the file until it is fixed.
    /// </summary>
    required public bool Unreadable { get; init; }
}
