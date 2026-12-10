namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="ZoomViewModel"/> steps the document's zoom (PRD PLAIN-4).
/// </summary>
[TestClass]
public sealed class ZoomViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that zooming in and out steps through the levels from the one the zoom is at, including a
    /// level between steps that a hand-edited state file can hold.
    /// </summary>
    /// <param name="from">The level to start at.</param>
    /// <param name="zoomIn">Whether to zoom in, rather than out.</param>
    /// <param name="expected">The level afterwards.</param>
    [TestMethod]
    [DataRow(100, true, 110)]
    [DataRow(100, false, 90)]
    [DataRow(133, true, 150)]
    [DataRow(133, false, 125)]
    [DataRow(67, false, 50)]
    public void ZoomCommand_FromLevel_StepsToTheNextLevel(int from, bool zoomIn, int expected)
    {
        // Arrange (Given)
        ZoomViewModel zoom = new ZoomViewModel();
        zoom.Restore(new ZoomLevel(from));

        // Act (When)
        if (zoomIn)
        {
            zoom.ZoomInCommand.Execute(null);
        }
        else
        {
            zoom.ZoomOutCommand.Execute(null);
        }

        // Assert (Then)
        Assert.AreEqual(
            expected,
            zoom.Level.Percent,
            "The zoom should move one step from where it was.");
    }

    /// <summary>
    /// Unit test to verify that the zoom stops at its smallest and largest levels.
    /// </summary>
    [TestMethod]
    public void CanExecute_AtTheEnds_StopsTheZoom()
    {
        // Arrange (Given)
        ZoomViewModel smallest = new ZoomViewModel();
        ZoomViewModel largest = new ZoomViewModel();

        // Act (When)
        smallest.Restore(new ZoomLevel(ZoomLevel.Smallest));
        largest.Restore(new ZoomLevel(ZoomLevel.Largest));

        // Assert (Then)
        Assert.IsFalse(
            smallest.ZoomOutCommand.CanExecute(null),
            "The smallest level should not zoom out further.");
        Assert.IsFalse(
            largest.ZoomInCommand.CanExecute(null),
            "The largest level should not zoom in further.");
    }

    /// <summary>
    /// Unit test to verify that a change the user makes is reported and labeled, and that resetting returns to the
    /// normal size, which the status bar does not show.
    /// </summary>
    [TestMethod]
    public void ResetZoomCommand_AfterZoomingIn_ReturnsToNormalSize()
    {
        // Arrange (Given)
        ZoomViewModel zoom = new ZoomViewModel();
        int changes = 0;
        zoom.Changed += (_, _) => changes++;
        zoom.ZoomInCommand.Execute(null);
        string zoomedLabel = zoom.Label;

        // Act (When)
        zoom.ResetZoomCommand.Execute(null);

        // Assert (Then)
        Assert.AreEqual(
            "110%",
            zoomedLabel,
            "The status bar should show the level while zoomed.");
        Assert.IsFalse(
            zoom.IsZoomed,
            "The status bar should hide the level at the normal size.");
        Assert.AreEqual(
            2,
            changes,
            "Each change the user makes should be reported, to be shown and kept.");
    }

    /// <summary>
    /// Unit test to verify that restoring the kept level is not reported as a change to keep again.
    /// </summary>
    [TestMethod]
    public void Restore_KeptLevel_IsNotReported()
    {
        // Arrange (Given)
        ZoomViewModel zoom = new ZoomViewModel();
        int changes = 0;
        zoom.Changed += (_, _) => changes++;

        // Act (When)
        zoom.Restore(new ZoomLevel(150));

        // Assert (Then)
        Assert.AreEqual(
            0,
            changes,
            "Restoring the level should not write it back.");
    }

    #endregion Public Methods
}
