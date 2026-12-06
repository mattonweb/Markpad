namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the folders <see cref="Breadcrumbs"/> writes before each tab's title.
/// </summary>
[TestClass]
public sealed class BreadcrumbsTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a file shows the folder it is in, and an untitled tab shows none.
    /// </summary>
    [TestMethod]
    public void Write_DifferentNames_ShowsNearestFolder()
    {
        // Arrange (Given)
        IReadOnlyList<DocumentPath?> paths = Paths(@"C:\garden\beds\plan.md", null, @"C:\garden\notes.md");

        // Act (When)
        ImmutableArray<string> crumbs = Breadcrumbs.Write(paths);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "beds / ", string.Empty, "garden / " },
            crumbs.ToArray(),
            "Each file should show the folder it is in, and an untitled tab no folder.");
    }

    /// <summary>
    /// Unit test to verify that files of the same name in folders of different names show only their own folders.
    /// </summary>
    [TestMethod]
    public void Write_SameNameDifferentFolders_ShowsNearestFolder()
    {
        // Arrange (Given)
        IReadOnlyList<DocumentPath?> paths = Paths(@"C:\garden\beds\SKILL.md", @"C:\garden\paths\skill.md");

        // Act (When)
        ImmutableArray<string> crumbs = Breadcrumbs.Write(paths);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "beds / ", "paths / " },
            crumbs.ToArray(),
            "The folders already tell the files apart.");
    }

    /// <summary>
    /// Unit test to verify that files of the same name in folders of the same name show folders above until they
    /// differ, without case mattering, while a third file of another name shows only its own folder.
    /// </summary>
    [TestMethod]
    public void Write_SameNameSameFolder_ShowsFoldersUntilTheyDiffer()
    {
        // Arrange (Given)
        IReadOnlyList<DocumentPath?> paths = Paths(
            @"C:\garden\beds\skills\SKILL.md",
            @"C:\orchard\trees\Skills\SKILL.md",
            @"C:\garden\beds\skills\plan.md");

        // Act (When)
        ImmutableArray<string> crumbs = Breadcrumbs.Write(paths);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "beds / skills / ", "trees / Skills / ", "skills / " },
            crumbs.ToArray(),
            "The two SKILL.md files should show one folder more, which tells them apart.");
    }

    /// <summary>
    /// Unit test to verify that a file at a drive's root shows no folder, and that a file whose folders all match
    /// another's shows every folder it has.
    /// </summary>
    [TestMethod]
    public void Write_RootAndNested_ShowsWhatTheFileHas()
    {
        // Arrange (Given)
        IReadOnlyList<DocumentPath?> paths = Paths(@"C:\plan.md", @"D:\garden\plan.md", @"E:\garden\plan.md");

        // Act (When)
        ImmutableArray<string> crumbs = Breadcrumbs.Write(paths);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { string.Empty, "garden / ", "garden / " },
            crumbs.ToArray(),
            "A file should never show more folders than it is in, nor its drive.");
    }

    /// <summary>
    /// Unit test to verify that the tab strip writes its tabs' breadcrumbs again when a tab opens, closes, or is
    /// saved to another file.
    /// </summary>
    [TestMethod]
    public void TabStrip_TabsChange_WritesBreadcrumbsAgain()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel first = strip.Add(Snapshot(new TabId(Guid.NewGuid()), @"C:\garden\beds\plan.md"));
        TabViewModel second = strip.Add(Snapshot(new TabId(Guid.NewGuid()), null));
        string alone = first.Breadcrumb;

        // Act (When)
        strip.Update(Snapshot(second.Id, @"C:\orchard\beds\plan.md"));
        string together = first.Breadcrumb;
        strip.Remove(second);

        // Assert (Then)
        Assert.AreEqual("beds / ", alone, "A file alone should show its folder.");
        Assert.AreEqual("garden / beds / ", together, "A file of the same name should add a folder.");
        Assert.AreEqual("beds / ", first.Breadcrumb, "Closing the other tab should take the folder away again.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the tabs' files.
    /// </summary>
    /// <param name="paths">Each file, or <see langword="null"/> for an untitled tab.</param>
    /// <returns>The files.</returns>
    private static IReadOnlyList<DocumentPath?> Paths(params string?[] paths)
    {
        return paths.Select(static path => path is null ? (DocumentPath?)null : new DocumentPath(path)).ToList();
    }

    /// <summary>
    /// Makes a tab's snapshot.
    /// </summary>
    /// <param name="id">The tab.</param>
    /// <param name="path">Its file, or <see langword="null"/> when it is untitled.</param>
    /// <returns>The snapshot.</returns>
    private static TabSnapshot Snapshot(TabId id, string? path)
    {
        return new TabSnapshot
        {
            Id = id,
            Path = path is null ? null : new DocumentPath(path),
            Version = new TextVersion(1),
            Mode = TabMode.LivePreview,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = false,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    #endregion Private Methods
}
