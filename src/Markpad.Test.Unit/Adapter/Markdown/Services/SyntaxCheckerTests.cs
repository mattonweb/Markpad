namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Collections.Immutable;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ISyntaxChecker"/> service, which finds where a
/// YAML or TOML file breaks its syntax (PRD PLAIN-7).
/// </summary>
[TestClass]
public sealed class SyntaxCheckerTests
{
    /// <summary>
    /// An invented seed order whose second item's <c>packets</c> line lost two spaces of its indent.
    /// </summary>
    private const string MisindentedOrder =
        "items:\n"
        + "  - seed: Carrot 'Autumn King'\n"
        + "    packets: 2\n"
        + "    price: 2.49\n"
        + "  - seed: Broad bean 'Aquadulce'\n"
        + "  packets: 1\n"
        + "    price: 3.10\n";

    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// Registers the adapter before each test, as the application does.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._provider = MarkdownAdapterTestHost.CreateProvider(MarkdownAdapterTestHost.CreateGarden());
    }

    /// <summary>
    /// Disposes the adapter's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that valid text, an empty file and a YAML file of several documents give no problems.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="text">The text.</param>
    [TestMethod]
    [DataRow(DataFormat.Yaml, "bed: north\nrows:\n  - beans\n  - peas\n")]
    [DataRow(DataFormat.Yaml, "bed: north\n---\nbed: south\n")]
    [DataRow(DataFormat.Yaml, "")]
    [DataRow(DataFormat.Toml, "[vents]\nopen_above = 26\nmotors = [\"north\", \"south\"]\n")]
    [DataRow(DataFormat.Toml, "")]
    public void Check_ValidText_FindsNothing(DataFormat format, string text)
    {
        // Arrange (Given)
        ISyntaxChecker checker = this.Checker();

        // Act (When)
        ImmutableArray<SyntaxProblem> problems = checker.Check(format, text);

        // Assert (Then)
        Assert.IsEmpty(
            problems,
            "Valid text should have no problems.");
    }

    /// <summary>
    /// Unit test to verify that YAML with a line indented too little gives one problem on that line, worded without
    /// the places YamlDotNet writes before its message.
    /// </summary>
    [TestMethod]
    public void Check_MisindentedYaml_FindsTheLine()
    {
        // Arrange (Given)
        ISyntaxChecker checker = this.Checker();

        // Act (When)
        ImmutableArray<SyntaxProblem> problems = checker.Check(DataFormat.Yaml, MisindentedOrder);

        // Assert (Then)
        Assert.HasCount(
            1,
            problems,
            "YamlDotNet should report its first problem only.");
        Assert.AreEqual(
            6,
            LineOf(MisindentedOrder, problems[0].Range.From),
            "The problem should be on the line that lost its indent.");
        Assert.DoesNotStartWith(
            "(Line",
            problems[0].Message.Value,
            "The message should not repeat the place the underline shows.");
    }

    /// <summary>
    /// Unit test to verify that every broken TOML line gives one problem, in document order.
    /// </summary>
    [TestMethod]
    public void Check_BrokenToml_FindsEachLine()
    {
        // Arrange (Given)
        ISyntaxChecker checker = this.Checker();
        string text = "[vents]\nopen_above = \n\n[watering]\nlitres = \n";

        // Act (When)
        ImmutableArray<SyntaxProblem> problems = checker.Check(DataFormat.Toml, text);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { 2, 5 },
            problems.Select(problem => LineOf(text, problem.Range.From)).ToArray(),
            "Each key with no value should be one problem.");
    }

    /// <summary>
    /// Unit test to verify that a TOML key given twice in a table is a problem on its second line.
    /// </summary>
    [TestMethod]
    public void Check_TomlKeyGivenTwice_FindsTheSecond()
    {
        // Arrange (Given)
        ISyntaxChecker checker = this.Checker();
        string text = "[vents]\nopen_above = 26\nopen_above = 27\n";

        // Act (When)
        ImmutableArray<SyntaxProblem> problems = checker.Check(DataFormat.Toml, text);

        // Assert (Then)
        Assert.HasCount(
            1,
            problems,
            "The key given twice should be one problem.");
        Assert.AreEqual(
            3,
            LineOf(text, problems[0].Range.From),
            "The problem should be on the second time the key is given.");
    }

    /// <summary>
    /// Unit test to verify that a problem's range stays within the text and never ends before it starts.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="text">The text.</param>
    [TestMethod]
    [DataRow(DataFormat.Yaml, "rows: [beans")]
    [DataRow(DataFormat.Yaml, "bed: 'north")]
    [DataRow(DataFormat.Toml, "title = \"Greenhouse")]
    [DataRow(DataFormat.Toml, "[vents")]
    public void Check_TextBrokenAtTheEnd_KeepsTheRangeInTheText(DataFormat format, string text)
    {
        // Arrange (Given)
        ISyntaxChecker checker = this.Checker();

        // Act (When)
        ImmutableArray<SyntaxProblem> problems = checker.Check(format, text);

        // Assert (Then)
        Assert.IsNotEmpty(
            problems,
            "Text broken at its end should have a problem.");
        Assert.IsTrue(
            problems.All(problem => problem.Range.To.Value <= text.Length),
            "Every problem should end within the text.");
    }

    /// <summary>
    /// Unit test to verify that text nested far deeper than any file needs is a problem, not a crash.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="key">The text before the nesting.</param>
    [TestMethod]
    [DataRow(DataFormat.Yaml, "rows: ")]
    [DataRow(DataFormat.Toml, "rows = ")]
    public void Check_DeeplyNestedText_FindsAProblem(DataFormat format, string key)
    {
        // Arrange (Given)
        ISyntaxChecker checker = this.Checker();
        string text = key + new string('[', 20000);

        // Act (When)
        ImmutableArray<SyntaxProblem> problems = checker.Check(format, text);

        // Assert (Then)
        Assert.IsNotEmpty(
            problems,
            "Unclosed nesting should be a problem.");
    }

    /// <summary>
    /// Unit test to verify that a file broken on many lines lists no more problems than the checker's limit.
    /// </summary>
    [TestMethod]
    public void Check_TomlBrokenOnEveryLine_ListsAtMostTheLimit()
    {
        // Arrange (Given)
        ISyntaxChecker checker = this.Checker();
        string text = string.Concat(Enumerable.Repeat("litres = \n", 500));

        // Act (When)
        ImmutableArray<SyntaxProblem> problems = checker.Check(DataFormat.Toml, text);

        // Assert (Then)
        Assert.HasCount(
            ISyntaxChecker.MostProblems,
            problems,
            "A broken file should not list more problems than the limit.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a place's line, from 1.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="offset">The place.</param>
    /// <returns>The line.</returns>
    private static int LineOf(string text, SourceOffset offset)
    {
        return text.AsSpan(0, offset.Value).Count('\n') + 1;
    }

    /// <summary>
    /// Gets the checker the adapter registers.
    /// </summary>
    /// <returns>The checker.</returns>
    private ISyntaxChecker Checker()
    {
        return this._provider!.GetRequiredService<ISyntaxChecker>();
    }

    #endregion Private Methods
}
