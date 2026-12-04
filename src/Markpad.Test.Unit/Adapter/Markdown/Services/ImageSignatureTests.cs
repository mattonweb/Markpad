namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Text;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ImageSignature"/> class.
/// </summary>
[TestClass]
public sealed class ImageSignatureTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that each image format PRD IMG-3 lists is recognized from its first bytes.
    /// </summary>
    /// <param name="hex">The file's first bytes, in hexadecimal.</param>
    /// <param name="expected">The expected content type.</param>
    [TestMethod]
    [DataRow("89504E470D0A1A0A0000000D", "image/png")]
    [DataRow("FFD8FFE000104A464946", "image/jpeg")]
    [DataRow("474946383961", "image/gif")]
    [DataRow("474946383761", "image/gif")]
    [DataRow("524946462400000057454250565038", "image/webp")]
    [DataRow("0000001C6674797061766966", "image/avif")]
    [DataRow("424D3A000000", "image/bmp")]
    [DataRow("0000010001001010", "image/x-icon")]
    public void Detect_KnownFormat_GivesContentType(string hex, string expected)
    {
        // Arrange (Given)
        byte[] head = Convert.FromHexString(hex);

        // Act (When)
        MediaType? type = ImageSignature.Detect(head);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            type?.Value,
            $"'{hex}' should be {expected}.");
    }

    /// <summary>
    /// Unit test to verify that SVG text is recognized, with or without a declaration or byte-order mark.
    /// </summary>
    /// <param name="text">The file's first text.</param>
    [TestMethod]
    [DataRow("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>")]
    [DataRow("<?xml version=\"1.0\"?>\n<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>")]
    [DataRow("﻿  <svg></svg>")]
    public void Detect_SvgText_IsSvg(string text)
    {
        // Arrange (Given)
        byte[] head = Encoding.UTF8.GetBytes(text);

        // Act (When)
        MediaType? type = ImageSignature.Detect(head);

        // Assert (Then)
        Assert.AreEqual(
            "image/svg+xml",
            type?.Value,
            "SVG text should be recognized.");
    }

    /// <summary>
    /// Unit test to verify that bytes in no image format are not recognized, so they are never served.
    /// </summary>
    /// <param name="text">The file's first text.</param>
    [TestMethod]
    [DataRow("Plant the beans after the last frost.")]
    [DataRow("<html><body>Not an image</body></html>")]
    [DataRow("")]
    public void Detect_NotAnImage_IsNull(string text)
    {
        // Arrange (Given)
        byte[] head = Encoding.UTF8.GetBytes(text);

        // Act (When)
        MediaType? type = ImageSignature.Detect(head);

        // Assert (Then)
        Assert.IsNull(
            type,
            $"'{text}' should not be recognized as an image.");
    }

    #endregion Public Methods
}
