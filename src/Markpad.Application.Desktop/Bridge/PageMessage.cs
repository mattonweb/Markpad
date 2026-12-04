namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// A message the page sends the host (docs/SDD.md section 4.6). <c>src/web/document/src/bridge.ts</c> declares the
/// same messages for the page and is kept in step with these records by hand until the schema export arrives.
/// </summary>
internal abstract record PageMessage;
