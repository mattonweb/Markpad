namespace Markpad.Test.Unit;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests that hold the solution to the dotnet-solution-architecture skill: project names, the
/// direction of every project reference, and the public surface of every class library.
/// </summary>
[TestClass]
public sealed class SolutionArchitectureTests
{
    /// <summary>
    /// The project kinds each kind may reference (skill section 4). Test projects may reference anything but a test.
    /// </summary>
    private static readonly Dictionary<string, string[]> AllowedReferences = new Dictionary<string, string[]>
    {
        ["Application"] = ["Orchestrator", "Adapter", "Library"],
        ["Orchestrator"] = ["Adapter", "Library"],
        ["Adapter"] = ["Library"],
        ["Library"] = ["Library"],
        ["Test"] = ["Application", "Orchestrator", "Adapter", "Library"],
    };

    #region Public Methods

    /// <summary>
    /// Unit test to verify that every project in the solution is named <c>Markpad.{Kind}.{Name}</c> with one of the
    /// five kinds.
    /// </summary>
    [TestMethod]
    public void Solution_EveryProject_FollowsTheNamingPattern()
    {
        // Arrange (Given)
        Regex pattern = new Regex(@"^Markpad\.(Application|Adapter|Library|Orchestrator|Test)\.[A-Z][A-Za-z0-9]*(\.[A-Z][A-Za-z0-9]*)*$");

        // Act (When)
        string[] projects = ReadProjectPaths().Select(ProjectName).ToArray();

        // Assert (Then)
        Assert.IsNotEmpty(
            projects,
            "The solution should list its projects.");
        foreach (string project in projects)
        {
            StringAssert.Matches(
                project,
                pattern,
                $"Project '{project}' should be named Markpad.{{Kind}}.{{Name}}.");
        }
    }

    /// <summary>
    /// Unit test to verify that every project reference points in a direction the skill allows: no Adapter to
    /// Adapter, no Orchestrator to Orchestrator, nothing to an Application or a test.
    /// </summary>
    [TestMethod]
    public void Solution_EveryProjectReference_PointsInAnAllowedDirection()
    {
        // Arrange (Given)
        string[] projectPaths = ReadProjectPaths();

        // Act (When)
        string[] violations = projectPaths.SelectMany(FindDisallowedReferences).ToArray();

        // Assert (Then)
        Assert.IsEmpty(
            violations,
            "Disallowed project references: " + string.Join("; ", violations));
    }

    /// <summary>
    /// Unit test to verify that every Library, Adapter and Orchestrator makes public only its
    /// <c>Configuration</c> and <c>Contracts</c> namespaces and its <c>ServiceCollectionExtensions</c> class. Loading
    /// each assembly by name also fails when a class library is missing from this test project's references.
    /// </summary>
    [TestMethod]
    public void Solution_EveryClassLibrary_ExposesOnlyItsPublicSurface()
    {
        // Arrange (Given)
        string[] libraries = ReadProjectPaths()
            .Select(ProjectName)
            .Where(static name => KindOf(name) is "Library" or "Adapter" or "Orchestrator")
            .ToArray();

        // Act (When)
        string[] violations = libraries.SelectMany(FindDisallowedPublicTypes).ToArray();

        // Assert (Then)
        Assert.IsNotEmpty(
            libraries,
            "The solution should hold at least one class library.");
        Assert.IsEmpty(
            violations,
            "Public types outside Configuration, Contracts and ServiceCollectionExtensions: " + string.Join("; ", violations));
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads the full path of every project the solution file lists.
    /// </summary>
    /// <returns>The project file paths.</returns>
    private static string[] ReadProjectPaths()
    {
        string sourceFolder = FindSourceFolder();
        XDocument solution = XDocument.Load(Path.Combine(sourceFolder, "Markpad.slnx"));
        return solution
            .Descendants("Project")
            .Select(static project => (string?)project.Attribute("Path"))
            .OfType<string>()
            .Select(path => Path.GetFullPath(Path.Combine(sourceFolder, path)))
            .ToArray();
    }

    /// <summary>
    /// Finds the <c>src</c> folder by walking up from the test assembly until <c>Markpad.slnx</c> appears.
    /// </summary>
    /// <returns>The folder's full path.</returns>
    private static string FindSourceFolder()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Markpad.slnx")))
        {
            folder = folder.Parent;
        }

        Assert.IsNotNull(
            folder,
            "Markpad.slnx should be in a folder above the test assembly.");
        return folder.FullName;
    }

    /// <summary>
    /// Lists one project's references that its kind may not make.
    /// </summary>
    /// <param name="projectPath">The project file's path.</param>
    /// <returns>A description of each disallowed reference.</returns>
    private static IEnumerable<string> FindDisallowedReferences(string projectPath)
    {
        string project = ProjectName(projectPath);
        string[] allowed = AllowedReferences.GetValueOrDefault(KindOf(project), []);
        return XDocument.Load(projectPath)
            .Descendants("ProjectReference")
            .Select(static reference => (string?)reference.Attribute("Include"))
            .OfType<string>()
            .Select(static include => ProjectName(include.Replace('\\', '/')))
            .Where(referenced => !allowed.Contains(KindOf(referenced)))
            .Select(referenced => $"{project} -> {referenced}");
    }

    /// <summary>
    /// Lists one class library's public types that are outside its public surface.
    /// </summary>
    /// <param name="assemblyName">The project and assembly name.</param>
    /// <returns>The full name of each disallowed public type.</returns>
    private static IEnumerable<string> FindDisallowedPublicTypes(string assemblyName)
    {
        Assembly assembly = Assembly.Load(new AssemblyName(assemblyName));
        string[] allowedNamespaces = [assemblyName + ".Configuration", assemblyName + ".Contracts"];
        return assembly
            .GetExportedTypes()
            .Where(type => !allowedNamespaces.Contains(type.Namespace))
            .Where(type => type.FullName != assemblyName + ".ServiceCollectionExtensions")
            .Select(static type => type.FullName ?? type.Name);
    }

    /// <summary>
    /// Gives a project's name from its file path.
    /// </summary>
    /// <param name="projectPath">The project file's path.</param>
    /// <returns>The name, such as <c>Markpad.Adapter.Markdown</c>.</returns>
    private static string ProjectName(string projectPath)
    {
        return Path.GetFileNameWithoutExtension(projectPath);
    }

    /// <summary>
    /// Gives a project's kind, the second part of its name.
    /// </summary>
    /// <param name="projectName">The project's name.</param>
    /// <returns>The kind, such as <c>Adapter</c>, or an empty string for a name with no kind.</returns>
    private static string KindOf(string projectName)
    {
        string[] parts = projectName.Split('.');
        return parts.Length > 1 ? parts[1] : string.Empty;
    }

    #endregion Private Methods
}
