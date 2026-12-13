namespace EasyDocFX.Tool;

/// <summary>
/// Empties the site folder before a build, so pages of removed types don't linger. It is the one folder the
/// tool writes outside <c>Library/</c> and the user picks it, so a marker file proves an earlier build made
/// it; a folder without one is never deleted, whatever its path (Assets, the project root, a home folder).
/// </summary>
internal static class OutputFolder
{
    public const string MARKER_FILE_NAME = ".easydocfx";

    /// <exception cref="ToolException">The folder holds files that an Easy DocFX build didn't write.</exception>
    public static void Prepare(string folder)
    {
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
        {
            if (!File.Exists(Path.Combine(folder, MARKER_FILE_NAME)))
            {
                throw new ToolException($"The output folder {folder} already has files that Easy DocFX didn't write, so it isn't emptied for the site. "
                    + "Choose an empty or new folder in Project Settings > Easy DocFX, or empty this one yourself.");
            }

            Directory.Delete(folder, recursive: true);
        }

        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, MARKER_FILE_NAME), "This folder is the site Easy DocFX generates; it is emptied before each build.\n");
    }
}
