namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="FolderViewModel"/> lists a folder from the document bar, and
/// what its rows do.
/// </summary>
[TestClass]
public sealed class FolderViewModelTests
{
    /// <summary>
    /// The invented folder the selected tab's file is in.
    /// </summary>
    private static readonly FolderPath Beds = new FolderPath(@"C:\garden\beds");

    /// <summary>
    /// The invented folder inside it.
    /// </summary>
    private static readonly FolderPath Roses = new FolderPath(@"C:\garden\beds\roses");

    /// <summary>
    /// The selected tab's invented file.
    /// </summary>
    private static readonly DocumentPath Plan = new DocumentPath(@"C:\garden\beds\plan.md");

    /// <summary>
    /// Another invented file in the same folder.
    /// </summary>
    private static readonly DocumentPath Bulbs = new DocumentPath(@"C:\garden\beds\Bulbs.md");

    /// <summary>
    /// The tab strip, with the plan's tab selected.
    /// </summary>
    private TabStripViewModel? _tabs;

    /// <summary>
    /// The reader, which knows the beds and roses folders.
    /// </summary>
    private FakeFolderReader? _reader;

    /// <summary>
    /// The files the list asked to open.
    /// </summary>
    private List<DocumentPath>? _opened;

    /// <summary>
    /// The list under test.
    /// </summary>
    private FolderViewModel? _folder;

    /// <summary>
    /// Builds the list over a strip with the plan's tab selected, before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._tabs = new TabStripViewModel();
        this._tabs.Select(Snapshot(Plan));
        this._reader = new FakeFolderReader();
        this._reader.Listings[Beds] = new FolderListing { Folders = [Roses], Files = [Plan, Bulbs] };
        this._reader.Listings[Roses] = new FolderListing { Folders = [], Files = [] };
        this._opened = [];
        this._folder = new FolderViewModel(this._tabs, this._reader, this.OpenAsync);
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that clicking a folder in the document bar lists it: its path in the bar, its folders
    /// before its files, each by name, and the selected tab's file marked.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ShowCommand_Crumb_ListsFolder()
    {
        // Arrange (Given)
        FolderCrumb crumb = this._tabs!.SelectedTab!.Breadcrumb.Single();

        // Act (When)
        await this._folder!.ShowCommand.ExecuteAsync(crumb);

        // Assert (Then)
        Assert.IsTrue(this._folder.IsOpen, "The list should show in place of the page.");
        Assert.AreEqual("beds", this._folder.Name, "The bar should show the folder's name as its title.");
        CollectionAssert.AreEqual(
            new[] { "garden" },
            this._folder.Parents.Select(static parent => parent.Name).ToArray(),
            "The bar should show only the folder the listed folder is in.");
        Assert.IsTrue(this._folder.Parents[0].IsLink, "The folder above should be a link that goes up.");
        CollectionAssert.AreEqual(
            new[] { "roses", "Bulbs.md", "plan.md" },
            this._folder.Entries.Select(static entry => entry.Name).ToArray(),
            "Folders should come first, then files, each by name.");
        CollectionAssert.AreEqual(
            new[] { false, false, true },
            this._folder.Entries.Select(static entry => entry.IsCurrent).ToArray(),
            "Only the selected tab's file should be marked.");
    }

    /// <summary>
    /// Unit test to verify that a folder's row lists that folder, and an empty folder says so.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenEntryCommand_Folder_ListsIt()
    {
        // Arrange (Given)
        await this._folder!.ShowCommand.ExecuteAsync(this._tabs!.SelectedTab!.Breadcrumb.Single());
        FolderEntryViewModel roses = this._folder.Entries[0];

        // Act (When)
        await this._folder.OpenEntryCommand.ExecuteAsync(roses);

        // Assert (Then)
        Assert.AreEqual("roses", this._folder.Name, "The folder's row should list that folder.");
        Assert.AreEqual(0, this._folder.Entries.Length, "An empty folder should have no rows.");
        Assert.AreEqual("This folder is empty.", this._folder.Message, "An empty folder should say so.");
    }

    /// <summary>
    /// Unit test to verify that a file's row closes the list and opens the file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenEntryCommand_File_ClosesAndOpensIt()
    {
        // Arrange (Given)
        await this._folder!.ShowCommand.ExecuteAsync(this._tabs!.SelectedTab!.Breadcrumb.Single());
        FolderEntryViewModel bulbs = this._folder.Entries[1];

        // Act (When)
        await this._folder.OpenEntryCommand.ExecuteAsync(bulbs);

        // Assert (Then)
        Assert.IsFalse(this._folder.IsOpen, "The page should show again.");
        CollectionAssert.AreEqual(new[] { Bulbs }, this._opened, "The file should be opened.");
    }

    /// <summary>
    /// Unit test to verify that selecting another tab shows the page again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SelectedTab_Changed_Closes()
    {
        // Arrange (Given)
        await this._folder!.ShowCommand.ExecuteAsync(this._tabs!.SelectedTab!.Breadcrumb.Single());

        // Act (When)
        this._tabs.Select(Snapshot(Bulbs));

        // Assert (Then)
        Assert.IsFalse(this._folder.IsOpen, "Selecting a tab should show its page.");
    }

    /// <summary>
    /// Unit test to verify that a folder Windows will not list says so, with no rows.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task ShowCommand_Unlisted_SaysSo()
    {
        // Arrange (Given)
        FolderCrumb orchard = new FolderCrumb { Name = "orchard", Folder = new FolderPath(@"C:\orchard") };

        // Act (When)
        await this._folder!.ShowCommand.ExecuteAsync(orchard);

        // Assert (Then)
        Assert.IsTrue(this._folder.IsOpen, "The list should still show, with its message.");
        Assert.AreEqual(0, this._folder.Entries.Length, "There should be no rows.");
        StringAssert.StartsWith(this._folder.Message, "Markpad cannot list this folder", "The list should say why.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the snapshot of a tab with a file.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The snapshot.</returns>
    private static TabSnapshot Snapshot(DocumentPath path)
    {
        return new TabSnapshot
        {
            Id = new TabId(Guid.NewGuid()),
            Path = path,
            Version = new TextVersion(1),
            Mode = TabMode.LivePreview,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = false,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    /// <summary>
    /// Records a file the list asked to open.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>A completed task.</returns>
    private Task OpenAsync(DocumentPath path)
    {
        this._opened!.Add(path);
        return Task.CompletedTask;
    }

    #endregion Private Methods
}
