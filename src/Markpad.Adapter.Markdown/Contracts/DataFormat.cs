namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A data file's format, which <see cref="ISyntaxChecker"/> checks (PRD PLAIN-7).
/// </summary>
public enum DataFormat
{
    /// <summary>
    /// YAML, in a <c>.yml</c> or <c>.yaml</c> file.
    /// </summary>
    Yaml,

    /// <summary>
    /// TOML, in a <c>.toml</c> file.
    /// </summary>
    Toml,
}
