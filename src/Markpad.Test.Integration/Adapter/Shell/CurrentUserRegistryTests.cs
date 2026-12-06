namespace Markpad.Test.Integration.Adapter.Shell;

using System;
using System.Runtime.Versioning;
using Markpad.Adapter.Shell.Entities;
using Markpad.Adapter.Shell.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;

/// <summary>
/// Contains integration tests for verifying that <see cref="CurrentUserRegistry"/> writes and deletes real values
/// under <c>HKEY_CURRENT_USER</c>, as installing and uninstalling do. Each test works under a key of its own, which it
/// deletes afterwards, so it never touches Markpad's own registration.
/// </summary>
[TestClass]
[SupportedOSPlatform("windows")]
public sealed class CurrentUserRegistryTests
{
    /// <summary>
    /// The test's own key, under which it writes.
    /// </summary>
    private string _root = string.Empty;

    #region Public Methods

    /// <summary>
    /// Names a new key for each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._root = @"Software\MarkpadTest-" + Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// Deletes the test's key, whatever the test left.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        Registry.CurrentUser.DeleteSubKeyTree(this._root, throwOnMissingSubKey: false);
    }

    /// <summary>
    /// Unit test to verify that deleting a value leaves its key and the key's other values.
    /// </summary>
    [TestMethod]
    public void Delete_OneValue_KeepsTheOthers()
    {
        // Arrange (Given)
        CurrentUserRegistry registry = new CurrentUserRegistry();
        string key = this._root + @"\.md\OpenWithProgids";
        registry.Write(new RegistryEntry { Key = key, Name = "Markpad.Markdown", Data = string.Empty });
        registry.Write(new RegistryEntry { Key = key, Name = "Inkwell.Document", Data = string.Empty });

        // Act (When)
        registry.Delete(new RegistryEntry { Key = key, Name = "Markpad.Markdown", Data = string.Empty });

        // Assert (Then)
        using RegistryKey? kept = Registry.CurrentUser.OpenSubKey(key);
        CollectionAssert.AreEqual(
            new[] { "Inkwell.Document" },
            kept?.GetValueNames(),
            "Only the other program's value should be left.");
    }

    /// <summary>
    /// Unit test to verify that deleting a key removes everything under it, and that deleting what is not there
    /// changes nothing and does not fail, as uninstalling twice would.
    /// </summary>
    [TestMethod]
    public void DeleteKey_WithSubkeys_RemovesThemAll()
    {
        // Arrange (Given)
        CurrentUserRegistry registry = new CurrentUserRegistry();
        string key = this._root + @"\Markpad.Markdown";
        registry.Write(new RegistryEntry { Key = key + @"\shell\open\command", Name = string.Empty, Data = "open" });

        // Act (When)
        registry.DeleteKey(key);
        registry.DeleteKey(key);
        registry.Delete(new RegistryEntry { Key = key, Name = "Gone", Data = string.Empty });

        // Assert (Then)
        using RegistryKey? gone = Registry.CurrentUser.OpenSubKey(key);
        Assert.IsNull(
            gone,
            "The key and everything under it should be gone.");
    }

    #endregion Public Methods
}
