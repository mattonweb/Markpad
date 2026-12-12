namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="YamlFrontMatterReader"/> class.
/// </summary>
[TestClass]
public sealed class YamlFrontMatterReaderTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that scalars give one value each and a list gives one value per item, in document order.
    /// </summary>
    [TestMethod]
    public void Read_ScalarsAndList_ReturnsPropertiesInDocumentOrder()
    {
        // Arrange (Given)
        string yaml = "title: Seed list\ntags:\n  - herbs\n  - \"annuals\"\ncount: 12";

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A mapping should be read.");
        CollectionAssert.AreEqual(
            new[] { new PropertyName("title"), new PropertyName("tags"), new PropertyName("count") },
            new[] { properties[0].Name, properties[1].Name, properties[2].Name },
            "The names should be in document order.");
        CollectionAssert.AreEqual(
            new[] { new PropertyValue("herbs"), new PropertyValue("annuals") },
            properties[1].Values,
            "A list should give its items, without quotes.");
        Assert.AreEqual(
            "12",
            properties[2].Values[0].Value,
            "A number should be kept as written.");
    }

    /// <summary>
    /// Unit test to verify that an empty list gives a property with no values.
    /// </summary>
    [TestMethod]
    public void Read_EmptyList_ReturnsPropertyWithNoValues()
    {
        // Arrange (Given)
        string yaml = "aliases: []";

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A mapping should be read.");
        Assert.IsEmpty(
            properties[0].Values,
            "An empty list should give no values.");
    }

    /// <summary>
    /// Unit test to verify that a mapping inside a list is kept as its YAML source.
    /// </summary>
    [TestMethod]
    public void Read_MappingInsideList_ReturnsItsSourceText()
    {
        // Arrange (Given)
        string yaml = "beds: [{name: north, rows: 4}, south]";

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A mapping should be read.");
        CollectionAssert.AreEqual(
            new[] { new PropertyValue("{name: north, rows: 4}"), new PropertyValue("south") },
            properties[0].Values,
            "A nested mapping should be its source text, beside the plain item.");
    }

    /// <summary>
    /// Unit test to verify that an alias is shown by its name rather than expanded, so a chain of aliases cannot
    /// multiply the text.
    /// </summary>
    [TestMethod]
    public void Read_Alias_ReturnsAliasName()
    {
        // Arrange (Given)
        string yaml = "first: &shared basil\nsecond: *shared";

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A mapping should be read.");
        Assert.AreEqual(
            "*shared",
            properties[1].Values[0].Value,
            "An alias should be shown by name.");
    }

    /// <summary>
    /// Unit test to verify that YAML with a syntax error gives no properties rather than an exception.
    /// </summary>
    [TestMethod]
    public void Read_InvalidYaml_ReturnsNull()
    {
        // Arrange (Given)
        string yaml = "title: \"unclosed\ntags: [herbs";

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNull(
            properties,
            "Invalid YAML should give null.");
    }

    /// <summary>
    /// Unit test to verify that YAML whose root is not a mapping gives no properties.
    /// </summary>
    [TestMethod]
    public void Read_ScalarRoot_ReturnsNull()
    {
        // Arrange (Given)
        string yaml = "just a sentence";

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNull(
            properties,
            "A root that is not a mapping should give null.");
    }

    /// <summary>
    /// Unit test to verify that a mapping nested twenty thousand levels deep is read without recursion and kept as
    /// its source text.
    /// </summary>
    [TestMethod]
    public void Read_MappingNestedTwentyThousandDeep_ReturnsItsSourceText()
    {
        // Arrange (Given)
        string nested = string.Concat(Enumerable.Repeat("{a: ", 20000)) + "1" + new string('}', 20000);
        string yaml = "deep: " + nested;

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "A deep mapping should be read.");
        Assert.AreEqual(
            nested,
            properties[0].Values[0].Value,
            "The deep mapping should be kept as its source text.");
    }

    /// <summary>
    /// Unit test to verify that a single value's type is detected from its text, as Obsidian's Automatic type does,
    /// and that a quoted or tagged value stays text.
    /// </summary>
    /// <param name="value">The value, as written after the key.</param>
    /// <param name="expected">The type it should be read as.</param>
    [TestMethod]
    [DataRow("Spring planting", PropertyKind.Text)]
    [DataRow("true", PropertyKind.Checkbox)]
    [DataRow("FALSE", PropertyKind.Checkbox)]
    [DataRow("yes", PropertyKind.Text)]
    [DataRow("12", PropertyKind.Number)]
    [DataRow("-0.5", PropertyKind.Number)]
    [DataRow("1e3", PropertyKind.Number)]
    [DataRow("1.2.3", PropertyKind.Text)]
    [DataRow("2026-03-14", PropertyKind.Date)]
    [DataRow("2026-02-30", PropertyKind.Text)]
    [DataRow("2026-03-14T09:30", PropertyKind.DateTime)]
    [DataRow("2026-03-14 09:30:00Z", PropertyKind.DateTime)]
    [DataRow("2026-03-14T25:30", PropertyKind.Text)]
    [DataRow("\"12\"", PropertyKind.Text)]
    [DataRow("!!str true", PropertyKind.Text)]
    [DataRow("", PropertyKind.Text)]
    [DataRow("{name: Sample Gardener}", PropertyKind.Text)]
    public void Read_SingleValue_DetectsItsKind(string value, PropertyKind expected)
    {
        // Arrange (Given)
        string yaml = "sample: " + value;

        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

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
    /// Unit test to verify that a list is a list whatever it holds, written with dashes or brackets, even empty.
    /// </summary>
    /// <param name="yaml">The front matter.</param>
    [TestMethod]
    [DataRow("tags:\n  - herbs")]
    [DataRow("tags: [12, true]")]
    [DataRow("tags: []")]
    public void Read_List_IsListKind(string yaml)
    {
        // Act (When)
        DocumentProperty[]? properties = YamlFrontMatterReader.Read(yaml);

        // Assert (Then)
        Assert.IsNotNull(
            properties,
            "The front matter should be read.");
        Assert.AreEqual(
            PropertyKind.List,
            properties[0].Kind,
            "A list should be read as a list.");
    }

    /// <summary>
    /// Unit test to verify that a list of dashed lines is placed: its name, its whole lines, each item and its line,
    /// what starts an item's line, and where a new item goes.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_DashedList_PlacesItsItemsAndWhereANewItemGoes()
    {
        // Arrange (Given)
        string yaml = "title: Seed list\ntags:\n  - herbs\n  - \"annuals\"\ncount: 12";

        // Act (When)
        FrontMatterReading? reading = YamlFrontMatterReader.ReadPlaced(yaml);

        // Assert (Then)
        Assert.IsNotNull(
            reading,
            "The front matter should be read.");
        PropertyPlaces? tags = reading.Properties[1].Places;
        Assert.IsNotNull(
            tags?.List,
            "The list should be placed.");
        Assert.AreEqual(
            ("tags", "tags:\n  - herbs\n  - \"annuals\"\n", "  - "),
            (Slice(yaml, tags.Name), Slice(yaml, tags.Entry), tags.List.ItemPrefix),
            "The name, the whole lines and the item prefix should be placed.");
        string[] items =
        [
            Slice(yaml, tags.List.Items[0].Value!.Value),
            Slice(yaml, tags.List.Items[0].Entry!.Value),
            Slice(yaml, tags.List.Items[1].Value!.Value),
            Slice(yaml, tags.List.Items[1].Entry!.Value),
        ];
        CollectionAssert.AreEqual(
            new[] { "herbs", "  - herbs\n", "\"annuals\"", "  - \"annuals\"\n" },
            items,
            "Each item should be placed with its quotes, and with its line.");
        Assert.AreEqual(
            yaml.IndexOf("count", StringComparison.Ordinal),
            tags.List.InsertAt?.Value,
            "A new item should go at the start of the line after the last item.");
    }

    /// <summary>
    /// Unit test to verify that the last property's lines end where the closing fence starts, one past the text, and
    /// that a new property goes there too.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_LastProperty_EndsAtTheClosingFence()
    {
        // Arrange (Given)
        string yaml = "title: Seed list\ncount: 12";

        // Act (When)
        FrontMatterReading? reading = YamlFrontMatterReader.ReadPlaced(yaml);

        // Assert (Then)
        PropertyPlaces? count = reading?.Properties[1].Places;
        Assert.IsNotNull(
            count,
            "The front matter should be read and placed.");
        Assert.AreEqual(
            ("count: 12\n", "12", yaml.Length + 1),
            (Slice(yaml, count.Entry), Slice(yaml, count.Value!.Value), reading!.InsertAt?.Value),
            "The last property's lines and a new property's line should end at the closing fence.");
    }

    /// <summary>
    /// Unit test to verify that a property with no value is placed with an empty value right after its colon.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_NoValue_PlacesAnEmptyValueAfterTheColon()
    {
        // Act (When)
        FrontMatterReading? reading = YamlFrontMatterReader.ReadPlaced("summary:\nnext: 1");

        // Assert (Then)
        Assert.AreEqual(
            new SourceRange(new SourceOffset(8), new SourceOffset(8)),
            reading?.Properties[0].Places?.Value,
            "The empty value should be placed after the colon.");
    }

    /// <summary>
    /// Unit test to verify that a value only its source can show keeps its name and lines but has no value to edit.
    /// </summary>
    /// <param name="yaml">The front matter.</param>
    [TestMethod]
    [DataRow("notes: |\n  Sow in March.")]
    [DataRow("notes: !!str 12")]
    [DataRow("notes: &sowing March")]
    [DataRow("notes: {month: March}")]
    [DataRow("notes: \"Sow in\n  March\"")]
    public void ReadPlaced_ValueOnlySourceCanShow_HasNoValueToEdit(string yaml)
    {
        // Act (When)
        FrontMatterReading? reading = YamlFrontMatterReader.ReadPlaced(yaml);

        // Assert (Then)
        PropertyPlaces? places = reading?.Properties[0].Places;
        Assert.IsNotNull(
            places,
            "The property should be placed.");
        Assert.IsNull(
            places.Value,
            "Its value should not be editable in place.");
    }

    /// <summary>
    /// Unit test to verify that a nested item in a list of dashed lines has no place, and no new item can follow it.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_NestedLastItem_HasNoPlaceAndNoNewItem()
    {
        // Act (When)
        FrontMatterReading? reading = YamlFrontMatterReader.ReadPlaced("beds:\n  - north\n  - name: south\n    rows: 4");

        // Assert (Then)
        ListPlaces? list = reading?.Properties[0].Places?.List;
        Assert.IsNotNull(
            list,
            "The list should be placed.");
        Assert.AreEqual(
            (true, false, false),
            (list.Items[0].Value is not null, list.Items[1].Value is not null, list.InsertAt is not null),
            "Only the plain item should be editable, and no item should follow the nested one.");
    }

    /// <summary>
    /// Unit test to verify that a mapping written in braces is read but not placed, since no line can go inside it.
    /// </summary>
    [TestMethod]
    public void ReadPlaced_MappingInBraces_HasNoPlaces()
    {
        // Act (When)
        FrontMatterReading? reading = YamlFrontMatterReader.ReadPlaced("{title: Seed list}");

        // Assert (Then)
        Assert.IsNotNull(
            reading,
            "The front matter should be read.");
        Assert.AreEqual(
            (false, false),
            (reading.Properties[0].Places is not null, reading.InsertAt is not null),
            "A property inside braces should not be placed, and no new one should be offered.");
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
