namespace EasyDocFX.Tool;

/// <summary>
/// A failure the user can fix. Its message is shown as it is in the editor, so it says what went wrong
/// and what to do; anything else that escapes is a bug and is logged with its stack trace.
/// </summary>
internal sealed class ToolException(string message) : Exception(message);
