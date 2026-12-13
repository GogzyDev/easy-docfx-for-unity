namespace EasyDocFX.Tool.Tests;

internal sealed class ProgramTests
{
    /// <summary>The editor and CI decide success from the exit code alone.</summary>
    [TestCase(new[] { "--version" }, ExitCodes.SUCCESS)]
    [TestCase(new[] { "check" }, ExitCodes.SUCCESS)]
    [TestCase(new string[0], ExitCodes.USAGE)]
    [TestCase(new[] { "--unknown" }, ExitCodes.USAGE)]
    public void Run_ReturnsExitCodeForCommandLine(string[] args, int expected)
    {
        int exitCode = Program.Run(args, TextWriter.Null, TextWriter.Null);

        Assert.That(exitCode, Is.EqualTo(expected));
    }
}
