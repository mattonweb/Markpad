namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="TomlFrontMatterReader"/> class.
/// </summary>
[TestClass]
public sealed class TomlFrontMatterReaderTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that strings give their value without quotes, other scalars are shown as TOML, and an
    /// array gives one value per item, in document order.
    /// </summary>
    [TestMethod]
    public void Read_ScalarsAndArray_ReturnsPropertiesInDocumentOrder()
    {
        // Arrange (Given)
        string toml = "title = \"Seed list\"\ntags = [\"herbs\", 'annuals']\ncount = 12\nsown = 2026-03-14\nlate = false";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A table should be read.");
        CollectionAssert.AreEqual(
            new[] { "title", "tags", "count", "sown", "late" },
            properties.Select(static property => property.Name.Value).ToArray(),
            "The names should be in document order.");
        CollectionAssert.AreEqual(
            new[] { new PropertyValue("herbs"), new PropertyValue("annuals") },
            properties[1].Values,
            "An array should give its items, without quotes.");
        CollectionAssert.AreEqual(
            new[] { "12", "2026-03-14", "false" },
            properties.Skip(2).Select(static property => property.Values[0].Value).ToArray(),
            "A number, date and boolean should be shown as TOML writes them.");
    }

    /// <summary>
    /// Unit test to verify that an empty array gives a property with no values.
    /// </summary>
    [TestMethod]
    public void Read_EmptyArray_ReturnsPropertyWithNoValues()
    {
        // Arrange (Given)
        string toml = "aliases = []";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A table should be read.");
        Assert.IsEmpty(
            properties[0].Values,
            "An empty array should give no values.");
    }

    /// <summary>
    /// Unit test to verify that a table under its own header is shown as inline TOML, after the keys above it.
    /// </summary>
    [TestMethod]
    public void Read_TableUnderHeader_ReturnsItAsInlineToml()
    {
        // Arrange (Given)
        string toml = "title = \"Beds\"\n\n[owner]\nname = \"Sample Gardener\"\nplot = 12\n";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A table should be read.");
        Assert.AreEqual(
            "owner",
            properties[1].Name.Value,
            "The table should follow the keys above its header.");
        Assert.AreEqual(
            "{ name = \"Sample Gardener\", plot = 12 }",
            properties[1].Values[0].Value,
            "The table should be shown as inline TOML.");
    }

    /// <summary>
    /// Unit test to verify that an array of tables gives one value per table, and that tables and arrays inside them
    /// are written inline too, with keys and strings quoted where TOML needs it.
    /// </summary>
    [TestMethod]
    public void Read_ArrayOfTables_ReturnsEachTableAsInlineToml()
    {
        // Arrange (Given)
        string toml = "[[beds]]\nname = \"North \\\"A\\\"\"\nrows = [[1, 2], []]\n\n[[beds]]\n\"soil type\" = \"clay\"\n"
            + "empty = {}\n";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A table should be read.");
        CollectionAssert.AreEqual(
            new[]
            {
                new PropertyValue("{ name = \"North \\\"A\\\"\", rows = [[1, 2], []] }"),
                new PropertyValue("{ \"soil type\" = \"clay\", empty = {} }"),
            },
            properties[0].Values,
            "Each table should be one value, written as inline TOML.");
    }

    /// <summary>
    /// Unit test to verify that a table whose keys are written under two headers, with another table between them,
    /// is one property holding all its keys.
    /// </summary>
    [TestMethod]
    public void Read_TableReopenedUnderLaterHeader_ReturnsOnePropertyWithAllItsKeys()
    {
        // Arrange (Given)
        string toml = "[beds]\nnorth = 4\n\n[tools]\nspade = true\n\n[beds.south]\nrows = 2\n";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A table should be read.");
        CollectionAssert.AreEqual(
            new[] { "beds", "tools" },
            properties.Select(static property => property.Name.Value).ToArray(),
            "The table should be one property.");
        Assert.AreEqual(
            "{ north = 4, south = { rows = 2 } }",
            properties[0].Values[0].Value,
            "The table should hold the keys from both headers.");
    }

    /// <summary>
    /// Unit test to verify that numbers and dates are shown as TOML writes them, whatever form they were written in.
    /// </summary>
    [TestMethod]
    public void Read_NumbersAndDates_ReturnsThemAsTomlWritesThem()
    {
        // Arrange (Given)
        string toml = "seeds = 1_000\nmask = 0xff\nratio = 6.50\nfrost = 2026-04-18T06:00:00-05:00\nsow = 07:30:00";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A table should be read.");
        CollectionAssert.AreEqual(
            new[] { "1000", "255", "6.5", "2026-04-18T06:00:00-05:00", "07:30:00" },
            properties.Select(static property => property.Values[0].Value).ToArray(),
            "Each value should be shown as TOML writes it.");
    }

    /// <summary>
    /// Unit test to verify that TOML with a syntax error gives no properties rather than an exception.
    /// </summary>
    [TestMethod]
    public void Read_InvalidToml_ReturnsNull()
    {
        // Arrange (Given)
        string toml = "title = \"unclosed\ntags = [\"herbs\"";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNull(
            properties,
            "Invalid TOML should give null.");
    }

    /// <summary>
    /// Unit test to verify that a key given twice, which TOML forbids, gives no properties.
    /// </summary>
    [TestMethod]
    public void Read_DuplicateKey_ReturnsNull()
    {
        // Arrange (Given)
        string toml = "title = \"one\"\ntitle = \"two\"";

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNull(
            properties,
            "A duplicate key should give null.");
    }

    /// <summary>
    /// Unit test to verify that arrays nested twenty thousand levels deep give no properties rather than ending the
    /// process; the parser stops at 64 levels.
    /// </summary>
    [TestMethod]
    public void Read_ArrayNestedTwentyThousandDeep_ReturnsNull()
    {
        // Arrange (Given)
        string toml = "deep = " + new string('[', 20000) + new string(']', 20000);

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNull(
            properties,
            "Front matter nested too deeply should give null, and be shown as its source.");
    }

    /// <summary>
    /// Unit test to verify that each TOML value keeps the type TOML gave it.
    /// </summary>
    /// <param name="value">The value, as written after <c>sample =</c>.</param>
    /// <param name="expected">The type it should be read as.</param>
    [TestMethod]
    [DataRow("\"Spring planting\"", PropertyKind.Text)]
    [DataRow("\"12\"", PropertyKind.Text)]
    [DataRow("true", PropertyKind.Checkbox)]
    [DataRow("12", PropertyKind.Number)]
    [DataRow("0.5", PropertyKind.Number)]
    [DataRow("2026-03-14", PropertyKind.Date)]
    [DataRow("2026-03-14T09:30:00", PropertyKind.DateTime)]
    [DataRow("2026-03-14T09:30:00Z", PropertyKind.DateTime)]
    [DataRow("09:30:00", PropertyKind.Text)]
    [DataRow("{ name = \"Sample Gardener\" }", PropertyKind.Text)]
    [DataRow("[\"carrots\", \"beets\"]", PropertyKind.List)]
    [DataRow("[]", PropertyKind.List)]
    public void Read_Value_KeepsItsKind(string value, PropertyKind expected)
    {
        // Arrange (Given)
        string toml = "sample = " + value;

        // Act (When)
        DocumentProperty[]? properties = TomlFrontMatterReader.Read(toml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "The front matter should be read.");
        Assert.AreEqual(
            expected,
            properties[0].Kind,
            $"'{value}' should be read as {expected}.");
    }

    /// <summary>
    /// Unit test to verify that a key on its own line is placed, while a table built from dotted keys and a table
    /// under a header are shown only, and a new key goes after the last top-level key.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_DottedKeyAndTable_AreNotPlaced()
    {
        // Arrange (Given)
        string toml = "title = \"Seed list\" # spring\nsoil.ph = 6.5\n\n[owner]\nname = \"Sample Gardener\"";

        // Act (When)
        FrontMatterReading? reading = TomlFrontMatterReader.ReadPlaced(toml);

        // Assert (Then)
        PropertyPlaces? title = reading?.Properties[0].Places;
        Assert.IsNotNull(
            title,
            "A key on its own line should be placed.");
        Assert.AreEqual(
            ("title", "\"Seed list\"", "title = \"Seed list\" # spring\n"),
            (Slice(toml, title.Name), Slice(toml, title.Value!.Value), Slice(toml, title.Entry)),
            "The name, the value with its quotes, and the line with its comment should be placed.");
        CollectionAssert.AreEqual(
            new[] { false, false },
            new[] { reading!.Properties[1].Places is not null, reading.Properties[2].Places is not null },
            "Dotted keys and a table under a header should not be placed.");
        Assert.AreEqual(
            toml.IndexOf("\n\n", StringComparison.Ordinal) + 1,
            reading.InsertAt?.Value,
            "A new key should go on the line after the last top-level key.");
    }

    /// <summary>
    /// Unit test to verify that a quoted key is placed with its quotes and read without them.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_QuotedKey_PlacesItWithItsQuotes()
    {
        // Arrange (Given)
        string toml = "\"seed packets\" = 3";

        // Act (When)
        FrontMatterReading? reading = TomlFrontMatterReader.ReadPlaced(toml);

        // Assert (Then)
        PropertyPlaces? places = reading?.Properties[0].Places;
        Assert.IsNotNull(
            places,
            "The key should be placed.");
        Assert.AreEqual(
            ("seed packets", "\"seed packets\"", "3"),
            (reading!.Properties[0].Property.Name.Value, Slice(toml, places.Name), Slice(toml, places.Value!.Value)),
            "The name should be read without quotes and placed with them.");
    }

    /// <summary>
    /// Unit test to verify that a value only its source can show keeps its name and line but has no value to edit.
    /// </summary>
    /// <param name="value">The value, as written after <c>notes =</c>.</param>
    [TestMethod]
    [DataRow("\"\"\"Sow in March\"\"\"")]
    [DataRow("'''Sow in March'''")]
    [DataRow("{ month = \"March\" }")]
    [DataRow("[\"March\"]")]
    public void ReadPlaced_ValueOnlySourceCanShow_HasNoValueToEdit(string value)
    {
        // Act (When)
        FrontMatterReading? reading = TomlFrontMatterReader.ReadPlaced("notes = " + value);

        // Assert (Then)
        PropertyPlaces? places = reading?.Properties[0].Places;
        Assert.IsNotNull(
            places,
            "The key should be placed.");
        Assert.IsNull(
            places.Value,
            "Its value should not be editable as one value.");
    }

    /// <summary>
    /// Unit test to verify that an array is placed as a bracketed list, each plain item editable and a nested array
    /// not.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_Array_PlacesItsBracketsAndPlainItems()
    {
        // Arrange (Given)
        string toml = "rows = [\"carrots\", [1, 2]]";

        // Act (When)
        FrontMatterReading? reading = TomlFrontMatterReader.ReadPlaced(toml);

        // Assert (Then)
        ListPlaces? list = reading?.Properties[0].Places?.List;
        Assert.IsNotNull(
            list,
            "The array should be placed as a list.");
        string carrots = Slice(toml, list.Items[0].Value!.Value);
        Assert.AreEqual(
            (ListStyle.Brackets, "[\"carrots\", [1, 2]]", "\"carrots\"", false),
            (list.Style, Slice(toml, list.Brackets!.Value), carrots, list.Items[1].Value is not null),
            "The brackets and the plain item should be placed, and the nested array not.");
    }

    /// <summary>
    /// Unit test to verify that with no top-level key, a new key goes before the first table.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_OnlyATable_InsertsBeforeIt()
    {
        // Act (When)
        FrontMatterReading? reading = TomlFrontMatterReader.ReadPlaced("[owner]\nname = \"Sample Gardener\"");

        // Assert (Then)
        Assert.AreEqual(
            0,
            reading?.InsertAt?.Value,
            "A new key should go before the table.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets the text a range covers, in the front matter followed by the newline before its closing fence.
    /// </summary>
    /// <param name="text">The front matter text.</param>
    /// <param name="range">The range.</param>
    /// <returns>The text.</returns>
    private static string Slice(string text, SourceRange range)
    {
        return (text + "\n")[range.From.Value..range.To.Value];
    }

    #endregion Private Methods
}
