namespace EasyDocFX.Tool.Tests;

internal sealed class ManifestTests
{
    /// <summary>Editor code and Tools~ from different package versions must fail clearly, not build half a site.</summary>
    [Test]
    public void Load_RefusesOtherSchemaVersion()
    {
        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, """{ "SchemaVersion": 999, "ProjectFolder": "/p", "OutputFolder": "/o", "SiteTitle": "t", "Assemblies": [] }""");

            var exception = Assert.Throws<ToolException>(() => Manifest.Load(file));

            Assert.That(exception!.Message, Does.Contain("reinstall the package"));
        }
        finally
        {
            File.Delete(file);
        }
    }
}
