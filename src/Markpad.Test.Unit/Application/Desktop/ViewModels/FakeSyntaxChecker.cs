namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System.Collections.Generic;
using System.Collections.Immutable;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A syntax checker that records the formats it is asked to check and gives the same problems every time.
/// </summary>
internal sealed class FakeSyntaxChecker : ISyntaxChecker
{
    /// <summary>
    /// The problems every check gives.
    /// </summary>
    private readonly ImmutableArray<SyntaxProblem> _problems;

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeSyntaxChecker"/> class.
    /// </summary>
    /// <param name="problems">The problems every check gives.</param>
    public FakeSyntaxChecker(ImmutableArray<SyntaxProblem> problems)
    {
        this._problems = problems;
    }

    /// <summary>
    /// Gets the formats checked, in order.
    /// </summary>
    public List<DataFormat> Formats { get; } = [];

    /// <inheritdoc/>
    public ImmutableArray<SyntaxProblem> Check(DataFormat format, string text)
    {
        lock (this.Formats)
        {
            this.Formats.Add(format);
        }

        return this._problems;
    }
}
