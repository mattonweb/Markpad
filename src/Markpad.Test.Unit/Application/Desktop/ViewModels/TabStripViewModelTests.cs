namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="TabStripViewModel"/> names untitled tabs and moves a dragged tab.
/// </summary>
[TestClass]
public sealed class TabStripViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that untitled tabs are numbered from the second, while a tab with a file shows its name.
    /// </summary>
    [TestMethod]
    public void Add_UntitledTabs_NumbersThemFromTheSecond()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();

        // Act (When)
        strip.Add(Untitled());
        strip.Add(Saved(@"C:\garden\plan.md"));
        strip.Add(Untitled());
        strip.Add(Untitled());

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "Untitled", "plan.md", "Untitled 2", "Untitled 3" },
            strip.Tabs.Select(static tab => tab.Name).ToArray(),
            "Untitled tabs should be told apart by their numbers.");
    }

    /// <summary>
    /// Unit test to verify that a new untitled tab takes the lowest number no untitled tab shows: a closed tab's, or
    /// one whose tab has since been saved to a file.
    /// </summary>
    [TestMethod]
    public void Add_NumberFreed_UsesLowestFreeNumber()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel first = strip.Add(Untitled());
        TabViewModel second = strip.Add(Untitled());
        strip.Add(Untitled());
        strip.Remove(second);
        strip.Update(Snapshot(first.Id, @"C:\garden\beds.md"));

        // Act (When)
        TabViewModel fourth = strip.Add(Untitled());
        TabViewModel fifth = strip.Add(Untitled());

        // Assert (Then)
        Assert.AreEqual(
            "Untitled",
            fourth.Name,
            "The number a saved tab no longer shows should be used again first.");
        Assert.AreEqual(
            "Untitled 2",
            fifth.Name,
            "A closed tab's number should be used again next.");
    }

    /// <summary>
    /// Unit test to verify that a new untitled tab skips the numbers other windows' untitled tabs show, so two windows
    /// never both show Untitled.
    /// </summary>
    [TestMethod]
    public void Add_UntitledInAnotherWindow_SkipsItsNumber()
    {
        // Arrange (Given)
        TabStripViewModel other = new TabStripViewModel();
        other.Add(Untitled());
        TabStripViewModel strip = new TabStripViewModel();
        strip.UntitledEverywhere = () => other.UntitledNumbers().Concat(strip.UntitledNumbers());

        // Act (When)
        TabViewModel first = strip.Add(Untitled());
        TabViewModel second = strip.Add(Untitled());

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "Untitled 2", "Untitled 3" },
            new[] { first.Name, second.Name },
            "The numbers another window shows should be taken.");
    }

    /// <summary>
    /// Unit test to verify that a tab moved from another window keeps its number.
    /// </summary>
    [TestMethod]
    public void Add_GivenNumber_KeepsIt()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();

        // Act (When)
        TabViewModel moved = strip.Add(Untitled(), 3);

        // Assert (Then)
        Assert.AreEqual(
            "Untitled 3",
            moved.Name,
            "The moved tab should show the number it showed in its window.");
    }

    /// <summary>
    /// Unit test to verify that moving a tab puts it at its new place, keeps the selection without reporting a
    /// change of selection, and reports the new order.
    /// </summary>
    /// <param name="from">Where the moved tab starts.</param>
    /// <param name="to">Where it is moved to.</param>
    /// <param name="expected">The tabs' names afterwards.</param>
    [TestMethod]
    [DataRow(0, 2, "b.md,c.md,a.md")]
    [DataRow(2, 0, "c.md,a.md,b.md")]
    [DataRow(1, 9, "a.md,c.md,b.md")]
    public void Move_Tab_ReordersAndKeepsSelection(int from, int to, string expected)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        foreach (string name in new[] { "a.md", "b.md", "c.md" })
        {
            strip.Select(Saved(@"C:\garden\" + name));
        }

        TabViewModel selected = strip.Tabs[1];
        strip.SelectedTab = selected;
        List<TabViewModel?> selections = [];
        int reorders = 0;
        strip.SelectionChanged += (_, tab) => selections.Add(tab);
        strip.Reordered += (_, _) => reorders++;

        // Act (When)
        strip.Move(strip.Tabs[from], to);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            string.Join(',', strip.Tabs.Select(static tab => tab.Name)),
            "The tab should be at its new place.");
        Assert.AreSame(
            selected,
            strip.SelectedTab,
            "The selected tab should stay selected.");
        Assert.IsEmpty(
            selections,
            "A move should not count as a change of selection.");
        Assert.AreEqual(
            1,
            reorders,
            "The new order should be reported once.");
    }

    /// <summary>
    /// Unit test to verify that moving a tab to where it already is changes and reports nothing.
    /// </summary>
    [TestMethod]
    public void Move_SamePlace_ReportsNothing()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Saved(@"C:\garden\a.md"));
        strip.Add(Saved(@"C:\garden\b.md"));
        int reorders = 0;
        strip.Reordered += (_, _) => reorders++;

        // Act (When)
        strip.Move(tab, 0);

        // Assert (Then)
        Assert.AreEqual(
            0,
            reorders,
            "Nothing moved, so nothing should be reported.");
    }

    /// <summary>
    /// Unit test to verify that selecting a tab another window holds, as when its file is opened again, leaves this
    /// strip alone and lets that window show it (PRD TAB-4).
    /// </summary>
    [TestMethod]
    public void Select_TabHeldElsewhere_LeavesStripAlone()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabSnapshot tab = Saved(@"C:\garden\plan.md");
        TabId? shown = null;
        strip.ShowElsewhere = id =>
        {
            shown = id;
            return true;
        };

        // Act (When)
        strip.Select(tab);

        // Assert (Then)
        Assert.AreEqual(
            tab.Id,
            shown,
            "The window that holds the tab should show it.");
        Assert.IsEmpty(
            strip.Tabs,
            "This strip should not add a tab another window holds.");
    }

    /// <summary>
    /// Unit test to verify that a tab no window holds is added and selected, as with one window.
    /// </summary>
    [TestMethod]
    public void Select_TabHeldNowhere_AddsAndSelectsIt()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel { ShowElsewhere = _ => false };
        TabSnapshot tab = Saved(@"C:\garden\plan.md");

        // Act (When)
        strip.Select(tab);

        // Assert (Then)
        Assert.AreEqual(
            tab.Id,
            strip.SelectedTab?.Id,
            "The tab should be added and selected.");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes the snapshot of an untitled tab.
    /// </summary>
    /// <returns>The snapshot.</returns>
    private static TabSnapshot Untitled()
    {
        return Snapshot(new TabId(Guid.NewGuid()), null);
    }

    /// <summary>
    /// Makes the snapshot of a tab with a file.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The snapshot.</returns>
    private static TabSnapshot Saved(string path)
    {
        return Snapshot(new TabId(Guid.NewGuid()), path);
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

    #endregion
}
