namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="AddressResolver"/> class.
/// </summary>
[TestClass]
public sealed class AddressResolverTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that an address starting with <c>#</c> is a place in the same document.
    /// </summary>
    [TestMethod]
    public void Resolve_Fragment_IsFragment()
    {
        // Arrange (Given)
        string address = "#section-two";

        // Act (When)
        ResolvedAddress resolved = AddressResolver.Resolve(address, MarkdownAdapterTestHost.Location);

        // Assert (Then)
        Assert.AreEqual(
            AddressKind.Fragment,
            resolved.Kind,
            "A '#' address should be a fragment.");
    }

    /// <summary>
    /// Unit test to verify that web addresses are web addresses and keep their address.
    /// </summary>
    /// <param name="address">The address.</param>
    [TestMethod]
    [DataRow("https://example.com/seeds")]
    [DataRow("http://example.com/seeds")]
    public void Resolve_WebAddress_KeepsAddress(string address)
    {
        // Arrange (Given)
        DocumentLocation location = MarkdownAdapterTestHost.Location;

        // Act (When)
        ResolvedAddress resolved = AddressResolver.Resolve(address, location);

        // Assert (Then)
        Assert.AreEqual(
            AddressKind.Web,
            resolved.Kind,
            $"'{address}' should be a web address.");
        Assert.AreEqual(
            address,
            resolved.WebAddress?.OriginalString,
            $"'{address}' should keep its address.");
    }

    /// <summary>
    /// Unit test to verify that a mail address is a mail address and keeps its address.
    /// </summary>
    [TestMethod]
    public void Resolve_MailAddress_KeepsAddress()
    {
        // Arrange (Given)
        string address = "mailto:club@example.com";

        // Act (When)
        ResolvedAddress resolved = AddressResolver.Resolve(address, MarkdownAdapterTestHost.Location);

        // Assert (Then)
        Assert.AreEqual(
            AddressKind.Mail,
            resolved.Kind,
            "A mailto address should be a mail address.");
        Assert.AreEqual(
            address,
            resolved.WebAddress?.OriginalString,
            "The mail address should keep its address.");
    }

    /// <summary>
    /// Unit test to verify that a relative address resolves against the document's folder, decoding percent-encoding
    /// and dropping any query or fragment, with a leading slash read as the document's folder.
    /// </summary>
    /// <param name="address">The address as the HTML holds it.</param>
    /// <param name="expected">The expected full path.</param>
    [TestMethod]
    [DataRow("images/raised-bed.png", @"C:\garden\notes\images\raised-bed.png")]
    [DataRow("../shared/logo.png", @"C:\garden\shared\logo.png")]
    [DataRow("my%20bed.png", @"C:\garden\notes\my bed.png")]
    [DataRow("guide.md#planting", @"C:\garden\notes\guide.md")]
    [DataRow("images/bed.png?raw=true", @"C:\garden\notes\images\bed.png")]
    [DataRow("/images/bed.png", @"C:\garden\notes\images\bed.png")]
    public void Resolve_RelativeAddress_ResolvesAgainstDocumentFolder(string address, string expected)
    {
        // Arrange (Given)
        DocumentLocation location = MarkdownAdapterTestHost.Location;

        // Act (When)
        ResolvedAddress resolved = AddressResolver.Resolve(address, location);

        // Assert (Then)
        Assert.AreEqual(
            AddressKind.Local,
            resolved.Kind,
            $"'{address}' should be a local file.");
        Assert.AreEqual(
            expected,
            resolved.Path?.Value,
            $"'{address}' should resolve to '{expected}'.");
    }

    /// <summary>
    /// Unit test to verify that drive paths and <c>file:</c> addresses name the file they say, however they are
    /// written or encoded.
    /// </summary>
    /// <param name="address">The address as the HTML holds it.</param>
    [TestMethod]
    [DataRow(@"C:\pictures\bed.png")]
    [DataRow("C:/pictures/bed.png")]
    [DataRow("C:%5Cpictures%5Cbed.png")]
    [DataRow("file:///C:/pictures/bed.png")]
    public void Resolve_DrivePathOrFileAddress_IsThatFile(string address)
    {
        // Arrange (Given)
        string expected = @"C:\pictures\bed.png";

        // Act (When)
        ResolvedAddress resolved = AddressResolver.Resolve(address, null);

        // Assert (Then)
        Assert.AreEqual(
            AddressKind.Local,
            resolved.Kind,
            $"'{address}' should be a local file.");
        Assert.AreEqual(
            expected,
            resolved.Path?.Value,
            $"'{address}' should name '{expected}'.");
    }

    /// <summary>
    /// Unit test to verify that a relative address in a document not yet saved cannot be resolved.
    /// </summary>
    [TestMethod]
    public void Resolve_RelativeAddressWithoutLocation_IsUnresolvable()
    {
        // Arrange (Given)
        string address = "images/raised-bed.png";

        // Act (When)
        ResolvedAddress resolved = AddressResolver.Resolve(address, null);

        // Assert (Then)
        Assert.AreEqual(
            AddressKind.Unresolvable,
            resolved.Kind,
            "A relative address should be unresolvable without a location.");
    }

    /// <summary>
    /// Unit test to verify that script and data addresses, other schemes and network paths are blocked, however they
    /// are written.
    /// </summary>
    /// <param name="address">The address as the HTML holds it.</param>
    [TestMethod]
    [DataRow("javascript:alert(1)")]
    [DataRow("vbscript:msgbox(1)")]
    [DataRow("data:image/png;base64,AAAA")]
    [DataRow(@"\\server\share\bed.png")]
    [DataRow("//server/share/bed.png")]
    [DataRow("%5C%5Cserver%5Cshare%5Cbed.png")]
    [DataRow("file://server/share/bed.png")]
    public void Resolve_UnfollowedAddress_IsBlocked(string address)
    {
        // Arrange (Given)
        DocumentLocation location = MarkdownAdapterTestHost.Location;

        // Act (When)
        ResolvedAddress resolved = AddressResolver.Resolve(address, location);

        // Assert (Then)
        Assert.AreEqual(
            AddressKind.Blocked,
            resolved.Kind,
            $"'{address}' should be blocked.");
    }

    #endregion Public Methods
}
