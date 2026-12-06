namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Windows.Input;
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
    /// <param name="copyLink">The outline's command that copies a link to a heading, given the heading's item.</param>
    public OutlineItemViewModel(OutlineHeading heading, ICommand copyLink)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(copyLink);
        this._heading = heading;
        this.CopyLinkCommand = copyLink;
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

    /// <summary>
    /// Gets the heading, which Copy link to heading links to.
    /// </summary>
    public OutlineHeading Heading => this._heading;

    /// <summary>
    /// Gets the outline's command that copies a link to a heading, which the heading's right-click menu runs with this
    /// item, since the menu sees only the item.
    /// </summary>
    public ICommand CopyLinkCommand { get; }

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

    /// <summary>
    /// Tells whether the heading's anchor is the one a link names.
    /// </summary>
    /// <param name="anchor">The anchor, without its <c>#</c>, percent-decoded.</param>
    /// <returns>Whether it is.</returns>
    public bool HasAnchor(string anchor)
    {
        return string.Equals(this._heading.Anchor.Value, anchor, StringComparison.Ordinal);
    }

    #endregion Public Methods
}
