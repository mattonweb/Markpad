namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Opens the files of the render package: <c>render.js</c>, <c>render.css</c>, and the chunks and fonts they load.
/// They draw the math, diagrams and code highlighting in rendered HTML, and are built into this adapter from
/// <c>src/web/render</c>.
/// </summary>
public interface IRenderAssetReader
{
    /// <summary>
    /// Opens one file of the render package.
    /// </summary>
    /// <param name="path">The file's path inside the package, such as <c>render.js</c>.</param>
    /// <returns>The file, or <see langword="null"/> when the package has no such file.</returns>
    RenderAsset? Open(AssetPath path);
}
