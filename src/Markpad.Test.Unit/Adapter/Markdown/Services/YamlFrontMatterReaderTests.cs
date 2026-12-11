namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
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

    #endregion Public Methods
}
