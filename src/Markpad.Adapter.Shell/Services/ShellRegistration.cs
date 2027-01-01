namespace Markpad.Adapter.Shell.Services;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Shell.Entities;

/// <summary>
/// The registry values that make Markpad a handler for its file types, all under <c>HKEY_CURRENT_USER</c>
/// (docs/SDD.md section 6).
/// </summary>
internal static class ShellRegistration
{
    /// <summary>
    /// The name Markpad is registered under in Default apps.
    /// </summary>
    public const string ApplicationName = "Markpad";

    /// <summary>
    /// The program identifier for Markdown files.
    /// </summary>
    public const string MarkdownProgId = "Markpad.Markdown";

    /// <summary>
    /// The program identifier for plain-text files.
    /// </summary>
    public const string TextProgId = "Markpad.Text";

    /// <summary>
    /// Where Markpad's capabilities are described for Default apps.
    /// </summary>
    public const string CapabilitiesKey = @"Software\Markpad\Capabilities";

    /// <summary>
    /// Each extension and the program identifier that opens it (PRD OPEN-2). YAML and TOML go in "Open with" under
    /// the text identifier, and never in Default apps, so Markpad is offered for them but never becomes their program
    /// (PRD PLAIN-6).
    /// </summary>
    private static readonly KeyValuePair<string, string>[] Extensions =
    [
        new KeyValuePair<string, string>(".md", MarkdownProgId),
        new KeyValuePair<string, string>(".markdown", MarkdownProgId),
        new KeyValuePair<string, string>(".mdown", MarkdownProgId),
        new KeyValuePair<string, string>(".mkd", MarkdownProgId),
        new KeyValuePair<string, string>(".txt", TextProgId),
        new KeyValuePair<string, string>(".log", TextProgId),
        new KeyValuePair<string, string>(".yml", TextProgId),
        new KeyValuePair<string, string>(".yaml", TextProgId),
        new KeyValuePair<string, string>(".toml", TextProgId),
    ];

    #region Public Methods

    /// <summary>
    /// Lists every value to write, in order: the program identifiers, "Open with" for each extension, then the
    /// capabilities Default apps reads. Default apps offers Markdown only, until plain text starts fast enough to
    /// offer Markpad for it too (PRD open question 4).
    /// </summary>
    /// <param name="executable">The program.</param>
    /// <returns>The values.</returns>
    public static ImmutableArray<RegistryEntry> EntriesFor(ExecutablePath executable)
    {
        return
        [
            .. ProgIdEntries(MarkdownProgId, "Markdown document", executable),
            .. ProgIdEntries(TextProgId, "Text document", executable),
            .. Extensions.Select(static pair => Entry(OpenWithKey(pair.Key), pair.Value, string.Empty)),
            Entry(CapabilitiesKey, "ApplicationName", ApplicationName),
            Entry(CapabilitiesKey, "ApplicationDescription", "A Markdown viewer and editor."),
            .. Extensions
                .Where(static pair => pair.Value == MarkdownProgId)
                .Select(static pair => Entry(CapabilitiesKey + @"\FileAssociations", pair.Key, pair.Value)),
            Entry(@"Software\RegisteredApplications", ApplicationName, CapabilitiesKey),
        ];
    }

    /// <summary>
    /// Lists the keys Markpad owns outright, which unregistering deletes with everything under them: its two program
    /// identifiers and its own key, which holds the capabilities.
    /// </summary>
    /// <returns>The keys' paths.</returns>
    public static ImmutableArray<string> OwnedKeys()
    {
        return [@"Software\Classes\" + MarkdownProgId, @"Software\Classes\" + TextProgId, @"Software\Markpad"];
    }

    /// <summary>
    /// Lists the values Markpad writes into keys other programs share, which unregistering deletes one by one: its
    /// entry in each extension's "Open with" and in the registered applications.
    /// </summary>
    /// <param name="executable">The program.</param>
    /// <returns>The values.</returns>
    public static ImmutableArray<RegistryEntry> SharedEntriesFor(ExecutablePath executable)
    {
        ImmutableArray<string> owned = OwnedKeys();
        return [.. EntriesFor(executable).Where(entry => !owned.Any(key => IsUnder(entry.Key, key)))];
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gets whether a key is another key or one under it.
    /// </summary>
    /// <param name="key">The key's path.</param>
    /// <param name="parent">The other key's path.</param>
    /// <returns><see langword="true"/> when the key is the other key or below it.</returns>
    private static bool IsUnder(string key, string parent)
    {
        return key.Equals(parent, StringComparison.OrdinalIgnoreCase)
            || key.StartsWith(parent + @"\", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Lists the values of one program identifier: its name, its icon, and the command that opens a file.
    /// </summary>
    /// <param name="progId">The program identifier.</param>
    /// <param name="friendlyName">The name Explorer shows for the file type.</param>
    /// <param name="executable">The program.</param>
    /// <returns>The values.</returns>
    private static RegistryEntry[] ProgIdEntries(string progId, string friendlyName, ExecutablePath executable)
    {
        string key = @"Software\Classes\" + progId;
        string program = "\"" + executable.Value + "\"";
        return
        [
            Entry(key, string.Empty, friendlyName),
            Entry(key + @"\DefaultIcon", string.Empty, program + ",0"),
            Entry(key + @"\shell\open\command", string.Empty, program + " \"%1\""),
        ];
    }

    /// <summary>
    /// Gets the key that lists the programs in an extension's "Open with".
    /// </summary>
    /// <param name="extension">The extension, with its period.</param>
    /// <returns>The key's path.</returns>
    private static string OpenWithKey(string extension)
    {
        return @"Software\Classes\" + extension + @"\OpenWithProgids";
    }

    /// <summary>
    /// Makes one value.
    /// </summary>
    /// <param name="key">The key's path.</param>
    /// <param name="name">The value's name, or empty for the default value.</param>
    /// <param name="data">The value's data.</param>
    /// <returns>The value.</returns>
    private static RegistryEntry Entry(string key, string name, string data)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return new RegistryEntry { Key = key, Name = name, Data = data };
    }

    #endregion
}
