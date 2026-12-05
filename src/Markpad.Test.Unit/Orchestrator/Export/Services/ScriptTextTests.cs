namespace Markpad.Test.Unit.Orchestrator.Export.Services;

using Markpad.Orchestrator.Export.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ScriptText"/> class.
/// </summary>
[TestClass]
public sealed class ScriptTextTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that every sequence an HTML parser reads inside a script element is escaped, whatever its
    /// case, and nothing else changes.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <param name="expected">The escaped script.</param>
    [TestMethod]
    [DataRow("let end = '</script>';", "let end = '\\x3C/script>';")]
    [DataRow("let end = '</SCRIPT>';", "let end = '\\x3C/SCRIPT>';")]
    [DataRow("let start = `<script src=a>`;", "let start = `\\x3Cscript src=a>`;")]
    [DataRow("const comment = /<!--/;", "const comment = /\\x3C!--/;")]
    [DataRow("const sum = a < b;", "const sum = a < b;")]
    public void Escape_Script_EscapesParserSequences(string script, string expected)
    {
        // Arrange (Given)
        // The script is the row's.

        // Act (When)
        string escaped = ScriptText.Escape(script);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            escaped,
            "Only the sequences a parser acts on should change.");
    }

    #endregion Public Methods
}
