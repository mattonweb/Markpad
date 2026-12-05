namespace Markpad.Application.Desktop.ViewModels;

using System;
using Avalonia;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One heading in the outline panel (PRD NAV-1).
/// </summary>
internal sealed class OutlineItemViewModel
{
    /// <summary>
    /// How far each heading level is indented, in device-independent pixels.
    /// </summary>
    private const double IndentPerLevel = 14;

    /// <summary>
    /// The heading.
    /// </summary>
    private readonly OutlineHeading _heading;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="OutlineItemViewModel"/> class.
    /// </summary>
    /// <param name="heading">The heading.</param>
    public OutlineItemViewModel(OutlineHeading heading)
    {
        ArgumentNullException.ThrowIfNull(heading);
        this._heading = heading;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the heading's plain text.
    /// </summary>
    public string Text => this._heading.Text.Value;

    /// <summary>
    /// Gets the margin that indents the heading by its level.
    /// </summary>
    public Thickness Indent => new Thickness((this._heading.Level.Value - 1) * IndentPerLevel, 0, 0, 0);

    /// <summary>
    /// Gets where the heading starts in the source.
    /// </summary>
    public SourceOffset Position => this._heading.Position;

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Gets whether this item shows a heading.
    /// </summary>
    /// <param name="heading">The heading.</param>
    /// <returns><see langword="true"/> when the heading is the one this item shows, by value.</returns>
    public bool Shows(OutlineHeading heading)
    {
        return this._heading == heading;
    }

    #endregion Public Methods
}
