namespace Markpad.Test.Unit.Adapter.Shell.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using Markpad.Adapter.Shell;
using Markpad.Adapter.Shell.Configuration;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Shell.Entities;
using Markpad.Adapter.Shell.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="FileAssociations"/> registers Markpad with Windows for the current
/// user (PRD OPEN-2, OPEN-3), against a registry and a shell that only record what they are asked.
/// </summary>
[TestClass]
[SupportedOSPlatform("windows")]
public sealed class FileAssociationsTests
{
    /// <summary>
    /// An invented per-user install of Markpad.
    /// </summary>
    private const string Program = @"C:\Users\gardener\AppData\Local\Programs\Markpad\Markpad.exe";

    /// <summary>
    /// How the registry compares key paths and value names.
    /// </summary>
    private const StringComparison Ignore = StringComparison.OrdinalIgnoreCase;

    #region Public Methods

    /// <summary>
    /// Unit test to verify that registering adds Markpad to Explorer's Open with list for every file type it opens,
    /// with an open command that quotes both the program and the file.
    /// </summary>
    [TestMethod]
    public void Register_Writes_EveryOpenWithEntry()
    {
        // Arrange (Given)
        RecordingRegistry registry = new RecordingRegistry();
        IFileAssociations associations = Create(registry, new RecordingShell());

        // Act (When)
        bool registered = associations.Register();

        // Assert (Then)
        Assert.IsTrue(
            registered,
            "Registering should succeed.");
        CollectionAssert.AreEquivalent(
            new[] { ".md", ".markdown", ".mdown", ".mkd", ".txt", ".log", ".yml", ".yaml", ".toml" },
            registry.Entries
                .Where(entry => entry.Key.EndsWith(@"\OpenWithProgids", StringComparison.Ordinal))
                .Select(entry => entry.Key.Split('\\')[2])
                .ToArray(),
            "Every file type Markpad opens should list it in Open with.");
        Assert.Contains(
            entry => entry.Key == @"Software\Classes\Markpad.Markdown\shell\open\command"
                && entry.Data == "\"" + Program + "\" \"%1\"",
            registry.Entries,
            "The open command should quote the program and the file.");
    }

    /// <summary>
    /// Unit test to verify that only Markdown is offered in Default apps, since plain text waits for a faster start
    /// (PRD open question 4).
    /// </summary>
    [TestMethod]
    public void Register_Writes_OnlyMarkdownAsACapability()
    {
        // Arrange (Given)
        RecordingRegistry registry = new RecordingRegistry();
        IFileAssociations associations = Create(registry, new RecordingShell());

        // Act (When)
        associations.Register();

        // Assert (Then)
        CollectionAssert.AreEquivalent(
            new[] { ".md", ".markdown", ".mdown", ".mkd" },
            registry.Entries
                .Where(entry => entry.Key == @"Software\Markpad\Capabilities\FileAssociations")
                .Select(entry => entry.Name)
                .ToArray(),
            "Default apps should offer Markpad for Markdown only.");
    }

    /// <summary>
    /// Unit test to verify that Windows is told the associations changed, so Explorer shows them at once.
    /// </summary>
    [TestMethod]
    public void Register_Writes_TellsWindows()
    {
        // Arrange (Given)
        RecordingShell shell = new RecordingShell();
        IFileAssociations associations = Create(new RecordingRegistry(), shell);

        // Act (When)
        associations.Register();

        // Assert (Then)
        Assert.AreEqual(
            1,
            shell.Notifications,
            "Windows should be told once.");
    }

    /// <summary>
    /// Unit test to verify that a registry that refuses the write gives a failure, and Windows is not told.
    /// </summary>
    [TestMethod]
    public void Register_RegistryRefuses_Fails()
    {
        // Arrange (Given)
        RecordingShell shell = new RecordingShell();
        IFileAssociations associations = Create(new RecordingRegistry { Refuses = true }, shell);

        // Act (When)
        bool registered = associations.Register();

        // Assert (Then)
        Assert.IsFalse(
            registered,
            "Registering should fail.");
        Assert.AreEqual(
            0,
            shell.Notifications,
            "Windows should not be told of a change that did not happen.");
    }

    /// <summary>
    /// Unit test to verify that unregistering, as uninstalling does, removes everything registering wrote and tells
    /// Windows.
    /// </summary>
    [TestMethod]
    public void Unregister_AfterRegister_LeavesNothing()
    {
        // Arrange (Given)
        RecordingRegistry registry = new RecordingRegistry();
        RecordingShell shell = new RecordingShell();
        IFileAssociations associations = Create(registry, shell);
        associations.Register();

        // Act (When)
        bool unregistered = associations.Unregister();

        // Assert (Then)
        Assert.IsTrue(
            unregistered,
            "Unregistering should succeed.");
        Assert.IsEmpty(
            registry.Entries,
            "Nothing Markpad wrote should be left.");
        Assert.AreEqual(
            2,
            shell.Notifications,
            "Windows should be told of the registration and of its removal.");
    }

    /// <summary>
    /// Unit test to verify that unregistering keeps another program's values in the keys Markpad shares with it.
    /// </summary>
    [TestMethod]
    public void Unregister_OtherProgramInOpenWith_KeepsIt()
    {
        // Arrange (Given)
        RecordingRegistry registry = new RecordingRegistry();
        RegistryEntry other = new RegistryEntry
        {
            Key = @"Software\Classes\.md\OpenWithProgids",
            Name = "Inkwell.Document",
            Data = string.Empty,
        };
        registry.Write(other);
        IFileAssociations associations = Create(registry, new RecordingShell());
        associations.Register();

        // Act (When)
        associations.Unregister();

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { other },
            registry.Entries,
            "Only the other program's value should be left.");
    }

    /// <summary>
    /// Unit test to verify that a registry that refuses the change gives a failure, and Windows is not told.
    /// </summary>
    [TestMethod]
    public void Unregister_RegistryRefuses_Fails()
    {
        // Arrange (Given)
        RecordingShell shell = new RecordingShell();
        IFileAssociations associations = Create(new RecordingRegistry { Refuses = true }, shell);

        // Act (When)
        bool unregistered = associations.Unregister();

        // Assert (Then)
        Assert.IsFalse(
            unregistered,
            "Unregistering should fail.");
        Assert.AreEqual(
            0,
            shell.Notifications,
            "Windows should not be told of a change that did not happen.");
    }

    /// <summary>
    /// Unit test to verify that the Default apps page opens at Markpad's own entry.
    /// </summary>
    [TestMethod]
    public void DefaultAppsPage_Always_NamesMarkpad()
    {
        // Arrange (Given)
        IFileAssociations associations = Create(new RecordingRegistry(), new RecordingShell());

        // Act (When)
        Uri page = associations.DefaultAppsPage;

        // Assert (Then)
        Assert.AreEqual(
            "ms-settings:defaultapps?registeredAppUser=Markpad",
            page.OriginalString,
            "The page should open at Markpad's entry.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Registers the adapter with a fake registry and shell, and gets the file associations.
    /// </summary>
    /// <param name="registry">The registry.</param>
    /// <param name="shell">The shell.</param>
    /// <returns>The file associations.</returns>
    private static IFileAssociations Create(RecordingRegistry registry, RecordingShell shell)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton<ICurrentUserRegistry>(registry);
        services.AddSingleton<INativeShell>(shell);
        services.AddShellAdapter(new ShellOptions
        {
            InstanceName = new InstanceName("Markpad.Tests"),
            Executable = new ExecutablePath(Program),
        });
        using ServiceProvider provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IFileAssociations>();
    }

    #endregion Private Methods

    #region Nested Types

    /// <summary>
    /// A registry that keeps what is written, or refuses every write.
    /// </summary>
    private sealed class RecordingRegistry : ICurrentUserRegistry
    {
        /// <summary>
        /// Gets the entries written, in order.
        /// </summary>
        public List<RegistryEntry> Entries { get; } = [];

        /// <summary>
        /// Gets a value indicating whether every write is refused, as a locked-down registry would.
        /// </summary>
        public bool Refuses { get; init; }

        /// <inheritdoc/>
        public void Write(RegistryEntry entry)
        {
            if (this.Refuses)
            {
                throw new UnauthorizedAccessException("The invented registry is read-only.");
            }

            this.Entries.Add(entry);
        }

        /// <inheritdoc/>
        public void Delete(RegistryEntry entry)
        {
            this.RefuseIfReadOnly();
            this.Entries.RemoveAll(kept => Same(kept.Key, entry.Key) && Same(kept.Name, entry.Name));
        }

        /// <inheritdoc/>
        public void DeleteKey(string key)
        {
            this.RefuseIfReadOnly();
            this.Entries.RemoveAll(kept => Same(kept.Key, key) || kept.Key.StartsWith(key + @"\", Ignore));
        }

        /// <summary>
        /// Gets whether two key paths or value names are the same, as the registry compares them.
        /// </summary>
        /// <param name="first">The first.</param>
        /// <param name="second">The second.</param>
        /// <returns><see langword="true"/> when they differ at most in case.</returns>
        private static bool Same(string first, string second)
        {
            return string.Equals(first, second, Ignore);
        }

        /// <summary>
        /// Refuses a change when the registry is read-only.
        /// </summary>
        private void RefuseIfReadOnly()
        {
            if (this.Refuses)
            {
                throw new UnauthorizedAccessException("The invented registry is read-only.");
            }
        }
    }

    /// <summary>
    /// A shell that counts what it is asked.
    /// </summary>
    private sealed class RecordingShell : INativeShell
    {
        /// <summary>
        /// Gets how many times Windows was told the associations changed.
        /// </summary>
        public int Notifications { get; private set; }

        /// <inheritdoc/>
        public void NotifyAssociationsChanged()
        {
            this.Notifications++;
        }

        /// <inheritdoc/>
        public void AllowForeground()
        {
            // Nothing comes to the front in a test.
        }

        /// <inheritdoc/>
        public bool RegisterRestart()
        {
            return true;
        }
    }

    #endregion Nested Types
}
