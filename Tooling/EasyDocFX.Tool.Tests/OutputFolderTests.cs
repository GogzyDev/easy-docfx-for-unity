namespace EasyDocFX.Tool.Tests;

internal sealed class OutputFolderTests
{
    /// <summary>The site folder is user-chosen and emptied on every build, so a wrong path must never cost files.</summary>
    [Test]
    public void Prepare_EmptiesOnlyFoldersAnEarlierBuildMade()
    {
        string folder = Path.Combine(Path.GetTempPath(), "EasyDocFX.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "user-file.txt"), "");
            Assert.Throws<ToolException>(() => OutputFolder.Prepare(folder));
            Assert.That(Path.Combine(folder, "user-file.txt"), Does.Exist);

            File.Delete(Path.Combine(folder, "user-file.txt"));
            OutputFolder.Prepare(folder);
            File.WriteAllText(Path.Combine(folder, "old-page.html"), "");
            OutputFolder.Prepare(folder);
            Assert.That(Path.Combine(folder, "old-page.html"), Does.Not.Exist);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
