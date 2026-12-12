namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Markpad.Adapter.Markdown.Contracts;
using Tomlyn;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

/// <summary>
/// Detects the type of a front matter property's single value, as Obsidian's Automatic property type does. A list is
/// recognized by its reader, since only the reader sees the brackets or dashes.
/// </summary>
/// <remarks>
/// YAML gives no types of its own to an untagged plain scalar, so the text decides: <c>true</c> or <c>false</c> in
/// YAML 1.2's three spellings, a decimal number, a date written <c>yyyy-MM-dd</c>, or such a date with a time. A
/// quoted or tagged scalar is text, as the writer meant. TOML's values carry their types, which are taken as they are.
/// </remarks>
internal static partial class PropertyKinds
{
    #region Public Methods

    /// <summary>
    /// Detects the type of a YAML scalar.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>Its type; <see cref="PropertyKind.Text"/> for a quoted or tagged scalar.</returns>
    public static PropertyKind OfYaml(Scalar scalar)
    {
        ArgumentNullException.ThrowIfNull(scalar);
        if (scalar.Style != ScalarStyle.Plain || !scalar.Tag.IsEmpty)
        {
            return PropertyKind.Text;
        }

        string value = scalar.Value;
        return value switch
        {
            "true" or "True" or "TRUE" or "false" or "False" or "FALSE" => PropertyKind.Checkbox,
            _ when DecimalNumber().IsMatch(value) => PropertyKind.Number,
            _ when IsDate(value) => PropertyKind.Date,
            _ when DateAndTime().IsMatch(value) && IsDate(value[..10]) => PropertyKind.DateTime,
            _ => PropertyKind.Text,
        };
    }

    /// <summary>
    /// Detects the type of a TOML value that is not an array.
    /// </summary>
    /// <param name="value">The value, as Tomlyn's document model holds it.</param>
    /// <returns>Its type; <see cref="PropertyKind.Text"/> for a string, a table or a time of day.</returns>
    public static PropertyKind OfToml(object? value)
    {
        return value switch
        {
            bool => PropertyKind.Checkbox,
            long or double => PropertyKind.Number,
            TomlDateTime { Kind: TomlDateTimeKind.LocalDate } => PropertyKind.Date,
            TomlDateTime { Kind: TomlDateTimeKind.LocalTime } => PropertyKind.Text,
            TomlDateTime => PropertyKind.DateTime,
            _ => PropertyKind.Text,
        };
    }

    /// <summary>
    /// Tells whether a checkbox property's value is ticked.
    /// </summary>
    /// <param name="value">The value, <c>true</c> or <c>false</c> in any of their spellings.</param>
    /// <returns><see langword="true"/> for <c>true</c>.</returns>
    public static bool IsTicked(PropertyValue value)
    {
        return string.Equals(value.Value, "true", StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether text is a real calendar date written <c>yyyy-MM-dd</c>.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns><see langword="true"/> for a date.</returns>
    private static bool IsDate(string value)
    {
        return DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    /// <summary>
    /// Matches a decimal number, such as <c>12</c>, <c>-0.5</c> or <c>1e3</c>.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(
        @"^[-+]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][-+]?[0-9]+)?$",
        RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex DecimalNumber();

    /// <summary>
    /// Matches a date and a time, such as <c>2026-03-14T09:30</c> or <c>2026-03-14 09:30:00Z</c>, as YAML's
    /// timestamps and Obsidian's Date &amp; time properties write them.
    /// </summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex(
        @"^[0-9]{4}-[0-9]{2}-[0-9]{2}[Tt ](?:[01][0-9]|2[0-3]):[0-5][0-9]"
            + @"(?::[0-5][0-9](?:\.[0-9]+)?)?(?: ?(?:Z|[-+][0-9]{2}(?::?[0-9]{2})?))?$",
        RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex DateAndTime();

    #endregion
}
