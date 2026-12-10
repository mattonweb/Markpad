namespace Markpad.Test.Unit.Application.Desktop;

using System;
using Markpad.Application.Desktop;
using Markpad.Application.Desktop.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the addresses and folders <see cref="Composition"/> gives the window menu.
/// </summary>
[TestClass]
public sealed class CompositionTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that Report a problem opens the repository's bug form with the version and system filled in
    /// by the form's field ids, as <c>.github/ISSUE_TEMPLATE/bug.yml</c> names them.
    /// </summary>
    [TestMethod]
    public void ProblemReport_Address_FillsTheBugFormsFields()
    {
        // Arrange (Given)
        string version = Uri.EscapeDataString(RunLog.Version);
        string system = Uri.EscapeDataString(RunLog.System);

        // Act (When)
        Uri address = Composition.ProblemReport();

        // Assert (Then)
        Assert.AreEqual(
            $"https://github.com/mattonweb/Markpad/issues/new?template=bug.yml&version={version}&system={system}",
            address.AbsoluteUri,
            "The address should open the bug form with the version and system filled in.");
    }

    #endregion Public Methods
}
