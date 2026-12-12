namespace EasyDocFX.Tool;

/// <summary>
/// The tool's process exit codes. The editor, batchmode and CI read them, so a value never changes
/// meaning once released.
/// </summary>
internal static class ExitCodes
{
    public const int SUCCESS = 0;

    /// <summary>The command ran and failed; the log and status file say why.</summary>
    public const int FAILED = 1;

    /// <summary>The command line could not be understood; nothing was run.</summary>
    public const int USAGE = 2;
}
