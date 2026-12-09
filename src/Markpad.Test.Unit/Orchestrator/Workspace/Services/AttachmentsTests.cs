namespace Markpad.Test.Unit.Orchestrator.Workspace.Services;

using System;
using System.IO.Abstractions.TestingHelpers;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="Attachments"/> saves pasted and dropped images beside a tab's
/// document and writes their links (PRD IMG-9, docs/SDD.md section 4.5).
/// </summary>
[TestClass]
public sealed class AttachmentsTests
{
    /// <summary>
    /// The bytes of the invented image each test saves.
    /// </summary>
    private static readonly byte[] Image = [0x89, 0x50, 0x4E, 0x47];

    /// <summary>
    /// The fake file system.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The workspace the tabs open in.
    /// </summary>
    private IWorkspace? _workspace;

    /// <summary>
    /// The service under test.
    /// </summary>
    private IAttachments? _attachments;

    /// <summary>
    /// Builds the services over a fake file system holding the invented note, at a fixed local time, before each
    /// test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._fileSystem.AddFile(DocumentsAdapterTestHost.Note.Value, new MockFileData("Beans\n"));
        FakeTimeProvider clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 14, 15, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        this._provider = WorkspaceTestHost.CreateProvider(this._fileSystem, clock, new FakeDocumentWatcher());
        this._workspace = this._provider.GetRequiredService<IWorkspace>();
        this._attachments = this._provider.GetRequiredService<IAttachments>();
    }

    /// <summary>
    /// Disposes the services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a pasted image is named after the local time and saved in the assets folder beside
    /// the document, with a link whose space is encoded.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task AttachAsync_PastedImage_SavesBesideDocumentAndLinksIt()
    {
        // Arrange (Given)
        TabId tab = await this.OpenNoteAsync();

        // Act (When)
        AttachOutcome outcome = await this._attachments!.AttachAsync(tab, null, Image);

        // Assert (Then)
        Assert.AreEqual(
            AttachStatus.Attached,
            outcome.Status,
            "The image should be saved.");
        Assert.AreEqual(
            @"C:\garden\notes\assets\Pasted image 20261205141500.png",
            outcome.Path?.Value,
            "The image should be named after the local time, in the assets folder beside the note.");
        Assert.AreEqual(
            "![Pasted image 20261205141500](assets/Pasted%20image%2020261205141500.png)",
            outcome.Markdown,
            "The link should name the image and encode its spaces.");
        Assert.IsTrue(
            this._fileSystem!.File.Exists(outcome.Path!.Value.Value),
            "The file should exist.");
    }

    /// <summary>
    /// Unit test to verify that a dropped image keeps its name, with characters a file name cannot hold made hyphens
    /// and those a link address cannot hold encoded.
    /// </summary>
    /// <param name="dropped">The dropped file's name.</param>
    /// <param name="expected">The Markdown expected.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("beds.jpg", "![beds](assets/beds.jpg)")]
    [DataRow("bed (east) #2.PNG", "![bed (east) #2](assets/bed%20%28east%29%20%232.PNG)")]
    [DataRow("bed:plan?.webp", "![bed-plan-](assets/bed-plan-.webp)")]
    [DataRow("[plan].gif", "![plan](assets/[plan].gif)")]
    [DataRow(".svg", "![image](assets/image.svg)")]
    public async Task AttachAsync_DroppedImage_KeepsItsName(string dropped, string expected)
    {
        // Arrange (Given)
        TabId tab = await this.OpenNoteAsync();

        // Act (When)
        AttachOutcome outcome = await this._attachments!.AttachAsync(tab, dropped, Image);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            outcome.Markdown,
            "The link should keep the dropped name.");
    }

    /// <summary>
    /// Unit test to verify that, in an Obsidian vault, a pasted image goes in the folder the vault's
    /// <c>attachmentFolderPath</c> names: the vault's own folder when there is no setting, it is <c>/</c>, the file
    /// is not JSON, or the folder would be outside the vault; beside the note for <c>./</c>; otherwise from the
    /// vault's folder. The link reads from the note's folder.
    /// </summary>
    /// <param name="settings">The vault's <c>app.json</c>, or <see langword="null"/> for none.</param>
    /// <param name="folder">The folder expected.</param>
    /// <param name="address">The link address expected.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(null, @"C:\garden", "../Pasted%20image%2020261205141500.png")]
    [DataRow("{ \"attachmentFolderPath\": \"/\" }", @"C:\garden", "../Pasted%20image%2020261205141500.png")]
    [DataRow("not json", @"C:\garden", "../Pasted%20image%2020261205141500.png")]
    [DataRow("{ \"attachmentFolderPath\": \"../..\" }", @"C:\garden", "../Pasted%20image%2020261205141500.png")]
    [DataRow("{ \"attachmentFolderPath\": \"./\" }", @"C:\garden\notes", "Pasted%20image%2020261205141500.png")]
    [DataRow(
        "{ \"attachmentFolderPath\": \"./bed photos\" }",
        @"C:\garden\notes\bed photos",
        "bed%20photos/Pasted%20image%2020261205141500.png")]
    [DataRow(
        "{ \"attachmentFolderPath\": \"files/images\" }",
        @"C:\garden\files\images",
        "../files/images/Pasted%20image%2020261205141500.png")]
    public async Task AttachAsync_InVault_SavesWhereVaultSays(string? settings, string folder, string address)
    {
        // Arrange (Given)
        this._fileSystem!.Directory.CreateDirectory(@"C:\garden\.obsidian");
        if (settings is not null)
        {
            this._fileSystem.AddFile(@"C:\garden\.obsidian\app.json", new MockFileData(settings));
        }

        TabId tab = await this.OpenNoteAsync();

        // Act (When)
        AttachOutcome outcome = await this._attachments!.AttachAsync(tab, null, Image);

        // Assert (Then)
        Assert.AreEqual(
            folder + @"\Pasted image 20261205141500.png",
            outcome.Path?.Value,
            "The image should be saved in the vault's attachment folder.");
        Assert.AreEqual(
            "![Pasted image 20261205141500](" + address + ")",
            outcome.Markdown,
            "The link should read from the note's folder.");
    }

    /// <summary>
    /// Unit test to verify that an image is refused, and nothing written, for an untitled tab, an unknown tab, a
    /// file that is not an image, and an image over 50 MB.
    /// </summary>
    /// <param name="untitled">Whether the tab is untitled rather than the note.</param>
    /// <param name="unknown">Whether the tab is one the workspace does not have.</param>
    /// <param name="fileName">The dropped file's name.</param>
    /// <param name="length">The image's size in bytes.</param>
    /// <param name="expected">The status expected.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(true, false, null, 4, AttachStatus.Untitled)]
    [DataRow(false, true, null, 4, AttachStatus.UnknownTab)]
    [DataRow(false, false, "plan.pdf", 4, AttachStatus.NotAnImage)]
    [DataRow(false, false, "plan", 4, AttachStatus.NotAnImage)]
    [DataRow(false, false, "plan.png", (50 * 1024 * 1024) + 1, AttachStatus.TooLarge)]
    public async Task AttachAsync_CannotSave_RefusesAndWritesNothing(
        bool untitled,
        bool unknown,
        string? fileName,
        int length,
        AttachStatus expected)
    {
        // Arrange (Given)
        TabId note = await this.OpenNoteAsync();
        TabId tab = untitled ? this._workspace!.CreateUntitled(TabMode.LivePreview).Id : note;
        TabId target = unknown ? new TabId(Guid.NewGuid()) : tab;

        // Act (When)
        AttachOutcome outcome = await this._attachments!.AttachAsync(target, fileName, new byte[length]);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            outcome.Status,
            "The image should be refused.");
        Assert.AreEqual(
            string.Empty,
            outcome.Markdown,
            "A refused image has no link.");
        Assert.IsFalse(
            this._fileSystem!.Directory.Exists(@"C:\garden\notes\assets"),
            "Nothing should be written.");
    }

    /// <summary>
    /// Unit test to verify that a dropped file already in the note's folder, or below it, is linked where it is and
    /// nothing is copied: an image to show, and any other file by its whole name.
    /// </summary>
    /// <param name="dropped">The dropped file.</param>
    /// <param name="expected">The Markdown expected.</param>
    /// <param name="image">Whether the link shows an image.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(@"C:\garden\notes\train-photo.jpg", "![train-photo](train-photo.jpg)", true)]
    [DataRow(@"C:\garden\notes\photos\bed 1.png", "![bed 1](photos/bed%201.png)", true)]
    [DataRow(@"C:\garden\notes\sowing.pdf", "[sowing.pdf](sowing.pdf)", false)]
    public async Task LinkAsync_FileBesideNote_LinksWhereItIs(string dropped, string expected, bool image)
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(dropped, new MockFileData(Image));
        TabId tab = await this.OpenNoteAsync();

        // Act (When)
        AttachOutcome outcome = await this._attachments!.LinkAsync(tab, new DocumentPath(dropped));

        // Assert (Then)
        Assert.AreEqual(expected, outcome.Markdown, "The link should lead to the file where it is.");
        Assert.AreEqual(image, outcome.IsImage, "Only an image should be linked to show.");
        Assert.IsFalse(this._fileSystem.Directory.Exists(@"C:\garden\notes\assets"), "Nothing should be copied.");
    }

    /// <summary>
    /// Unit test to verify that, in an Obsidian vault, a dropped file anywhere in the vault is linked where it is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task LinkAsync_FileElsewhereInVault_LinksWhereItIs()
    {
        // Arrange (Given)
        this._fileSystem!.Directory.CreateDirectory(@"C:\garden\.obsidian");
        this._fileSystem.AddFile(@"C:\garden\files\beds.png", new MockFileData(Image));
        TabId tab = await this.OpenNoteAsync();

        // Act (When)
        AttachOutcome outcome = await this._attachments!.LinkAsync(tab, new DocumentPath(@"C:\garden\files\beds.png"));

        // Assert (Then)
        Assert.AreEqual("![beds](../files/beds.png)", outcome.Markdown, "The link should read from the note's folder.");
        Assert.AreEqual(@"C:\garden\files\beds.png", outcome.Path?.Value, "The file linked should be the one dropped.");
    }

    /// <summary>
    /// Unit test to verify that a dropped file from outside the note's folder and vault is copied into the assets
    /// folder and linked there, whatever its type.
    /// </summary>
    /// <param name="dropped">The dropped file.</param>
    /// <param name="expected">The Markdown expected.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(@"C:\downloads\sowing.pdf", "[sowing.pdf](assets/sowing.pdf)")]
    [DataRow(@"C:\garden\files\beds.png", "![beds](assets/beds.png)")]
    public async Task LinkAsync_FileFromOutside_CopiesIntoAssets(string dropped, string expected)
    {
        // Arrange (Given)
        this._fileSystem!.AddFile(dropped, new MockFileData(Image));
        TabId tab = await this.OpenNoteAsync();

        // Act (When)
        AttachOutcome outcome = await this._attachments!.LinkAsync(tab, new DocumentPath(dropped));

        // Assert (Then)
        Assert.AreEqual(expected, outcome.Markdown, "The link should lead to the copy in the assets folder.");
        CollectionAssert.AreEqual(
            Image,
            await this._fileSystem.File.ReadAllBytesAsync(outcome.Path!.Value.Value),
            "The copy should hold the dropped file's bytes.");
        Assert.IsTrue(this._fileSystem.File.Exists(dropped), "The dropped file should stay where it was.");
    }

    /// <summary>
    /// Unit test to verify that a dropped file is refused for an untitled tab, and when a file from outside cannot be
    /// read.
    /// </summary>
    /// <param name="untitled">Whether the tab is untitled rather than the note.</param>
    /// <param name="expected">The status expected.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(true, AttachStatus.Untitled)]
    [DataRow(false, AttachStatus.Refused)]
    public async Task LinkAsync_CannotLink_Refuses(bool untitled, AttachStatus expected)
    {
        // Arrange (Given)
        TabId note = await this.OpenNoteAsync();
        TabId tab = untitled ? this._workspace!.CreateUntitled(TabMode.LivePreview).Id : note;

        // Act (When)
        AttachOutcome outcome = await this._attachments!.LinkAsync(tab, new DocumentPath(@"C:\downloads\missing.pdf"));

        // Assert (Then)
        Assert.AreEqual(expected, outcome.Status, "The file should be refused.");
        Assert.AreEqual(string.Empty, outcome.Markdown, "A refused file has no link.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Opens the invented note.
    /// </summary>
    /// <returns>Its tab.</returns>
    private async Task<TabId> OpenNoteAsync()
    {
        OpenOutcome opened = await this._workspace!.OpenAsync(DocumentsAdapterTestHost.Note, TabMode.LivePreview);
        return opened.Tab!.Id;
    }

    #endregion Private Methods
}
