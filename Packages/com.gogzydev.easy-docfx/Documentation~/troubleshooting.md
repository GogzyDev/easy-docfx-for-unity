# Troubleshooting

Start with the **Doctor** (**Tools > Documentation > Doctor**): it checks the .NET SDK, the build tool, DocFX, the
assemblies and the output folder, and says how to fix each problem. After a failed Generate, **Log** lists the build's
warnings and errors, and **Full log** shows everything.

| Problem | What to do |
| --- | --- |
| The .NET SDK isn't found | Install the [.NET SDK](https://dotnet.microsoft.com/download) 10 or newer (the runtime alone isn't enough). If `dotnet` is installed somewhere unusual, set its path in **Preferences > Easy DocFX**. Restart the editor after installing, so it sees the new `PATH`. |
| DocFX can't be downloaded | DocFX comes from NuGet: check the connection, and that your NuGet feeds and proxy settings (`dotnet nuget list source`) can reach nuget.org or a mirror of it. **Install** in the Doctor shows the error. |
| Unity types don't link to the Scripting Reference | The Unity cross-reference map couldn't be downloaded; the build log says why. The build uses the last copy it has, and tries again on the next Generate. |
| "None of the assemblies … is compiled by Unity" | The profile's **Assemblies** list names nothing Unity compiles. `Assembly-CSharp` exists only when the project has scripts outside assembly definitions; pick your assembly definitions instead. |
| "The output folder already has files that Easy DocFX didn't write" | The output folder is emptied before each build, so Easy DocFX only uses a new or empty folder, or one it made. Pick another **Output Folder**, or empty this one. |
| A type or member is missing | Check the **API Scope**, the **Rules** (exclude rules always win) and the defines: code under `#if` is documented only when its define is set. **Full log** says how many types and members the rules added or removed. |
| Warnings about XML comments or links | Double-click the warning in **Log** to open the file at the line. Comments need valid XML, and `cref` and `xref` must name existing types. |
| The site opens without a table of contents or search | It was opened from disk, where browsers block them. Use **Open site**, which serves it from `localhost`, or check that the preview server is on in **Preferences > Easy DocFX**. |
| The Unity CLI says downloads aren't allowed | It never shows a dialog. Generate once in the editor and allow the downloads, or install DocFX from the Doctor. (Batchmode downloads without asking.) |
| A batchmode run fails right away | Another editor has the project open; Unity can't open a project twice. Close it, or use the Unity CLI to drive the open editor. |

If a problem remains, [open an issue](https://github.com/GogzyDev/easy-docfx-for-unity/issues) with the Doctor's
results and the full log.
