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
/// Contains unit tests for verifying how <see cref="TabListViewModel"/> selects a tab and closes them all.
/// </summary>
[TestClass]
public sealed class TabListViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that choosing a tab in the list selects it.
    /// </summary>
    [TestMethod]
    public void SelectTab_OpenTab_SelectsIt()
    {
        // Arrange (Given)
        TabStripViewModel strip = Strip("a.md", "b.md", "c.md");
        TabListViewModel list = new TabListViewModel(strip, static _ => Task.CompletedTask);

        // Act (When)
        list.SelectTabCommand.Execute(strip.Tabs[0]);

        // Assert (Then)
        Assert.AreSame(
            strip.Tabs[0],
            strip.SelectedTab,
            "The chosen tab should be selected.");
    }

    /// <summary>
    /// Unit test to verify that Close all closes every tab, the selected one last.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CloseAll_EveryTabCloses_ClosesSelectedLast()
    {
        // Arrange (Given)
        TabStripViewModel strip = Strip("a.md", "b.md", "c.md");
        strip.SelectedTab = strip.Tabs[1];
        List<string> closed = [];
        TabListViewModel list = new TabListViewModel(strip, tab => Close(strip, tab, closed));

        // Act (When)
        await list.CloseAllCommand.ExecuteAsync(null);

        // Assert (Then)
        Assert.AreEqual(
            "a.md,c.md,b.md",
            string.Join(',', closed),
            "The other tabs should close in order, then the selected one.");
        Assert.IsFalse(
            strip.HasTabs,
            "No tab should be left open.");
    }

    /// <summary>
    /// Unit test to verify that Close all stops at a tab the user keeps, leaving it and the tabs after it open.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CloseAll_UserKeepsTab_StopsThere()
    {
        // Arrange (Given)
        TabStripViewModel strip = Strip("a.md", "b.md", "c.md");
        List<string> closed = [];
        TabListViewModel list = new TabListViewModel(
            strip,
            tab => tab.Name == "b.md" ? Task.CompletedTask : Close(strip, tab, closed));

        // Act (When)
        await list.CloseAllCommand.ExecuteAsync(null);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "b.md", "c.md" },
            strip.Tabs.Select(static tab => tab.Name).ToArray(),
            "The kept tab and the tab after it should stay open.");
    }

    /// <summary>
    /// Unit test to verify that a tab with unsaved changes is selected before it is closed, so the user sees which
    /// tab the question is about.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CloseAll_ModifiedTab_SelectsItFirst()
    {
        // Arrange (Given)
        TabStripViewModel strip = Strip("a.md", "b.md");
        strip.Update(Snapshot(strip.Tabs[0].Id, "a.md", modified: true));
        TabViewModel? selectedWhenAsked = null;
        TabListViewModel list = new TabListViewModel(
            strip,
            tab =>
            {
                selectedWhenAsked ??= strip.SelectedTab;
                strip.Remove(tab);
                return Task.CompletedTask;
            });

        // Act (When)
        await list.CloseAllCommand.ExecuteAsync(null);

        // Assert (Then)
        Assert.AreEqual(
            "a.md",
            selectedWhenAsked?.Name,
            "The tab with unsaved changes should be selected while it is asked about.");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes a tab strip with tabs for some files, the last of them selected.
    /// </summary>
    /// <param name="names">The files' names.</param>
    /// <returns>The tab strip.</returns>
    private static TabStripViewModel Strip(params string[] names)
    {
        TabStripViewModel strip = new TabStripViewModel();
        foreach (string name in names)
        {
            strip.Select(Snapshot(new TabId(Guid.NewGuid()), name, modified: false));
        }

        return strip;
    }

    /// <summary>
    /// Closes a tab as the window's Close command does when nothing needs asking, and records it.
    /// </summary>
    /// <param name="strip">The tab strip.</param>
    /// <param name="tab">The tab.</param>
    /// <param name="closed">The names of the tabs closed so far.</param>
    /// <returns>A completed task.</returns>
    private static Task Close(TabStripViewModel strip, TabViewModel tab, List<string> closed)
    {
        closed.Add(tab.Name);
        strip.Remove(tab);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Makes a tab's snapshot.
    /// </summary>
    /// <param name="id">The tab.</param>
    /// <param name="name">Its file's name.</param>
    /// <param name="modified">Whether it has unsaved changes.</param>
    /// <returns>The snapshot.</returns>
    private static TabSnapshot Snapshot(TabId id, string name, bool modified)
    {
        return new TabSnapshot
        {
            Id = id,
            Path = new DocumentPath(@"C:\garden\" + name),
            Version = new TextVersion(1),
            Mode = TabMode.LivePreview,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = modified,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    #endregion
}
