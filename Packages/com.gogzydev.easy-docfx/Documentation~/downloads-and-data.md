# Downloads and data

Easy DocFX runs on your machine and needs no account or service. This page lists everything it downloads, stores and
runs outside your project.

## Downloads

On the first Generate on a machine, Easy DocFX lists what it needs and asks before downloading. Batchmode downloads
without asking, since it runs unattended, as in CI. The Unity CLI never shows a dialog, so it fails until the downloads
were allowed once in the editor. The Doctor can also install DocFX ahead of time.

| What | From | Size | Why |
| --- | --- | --- | --- |
| DocFX 2.82.0 | NuGet, through `dotnet tool install`, so your NuGet feeds and proxy settings apply | About 290 MB | The documentation generator. Easy DocFX doesn't ship it. |
| The Unity cross-reference map | [UnityXrefMaps](https://github.com/NormandErwan/UnityXrefMaps) on `normanderwan.github.io`, one file per Unity version | About 30 MB | Links Unity types to the Scripting Reference. Refreshed after a month. Remove the **Unity** entry from **Cross-References** to do without it. |

Cross-references you add yourself by **URL** are downloaded on each Generate.

## Files on your machine

- **Downloads** are kept in one folder for all your projects: `~/.local/share/EasyDocFX` on Linux,
  `%LOCALAPPDATA%\EasyDocFX` on Windows and `~/Library/Application Support/EasyDocFX` on macOS. The Doctor shows its
  size, and **Remove** deletes it; the next Generate downloads what it needs again.
- **In the project:** the settings in `ProjectSettings/EasyDocFXSettings.asset`, intermediate files in
  `Library/EasyDocFX/`, the site in the output folder, and the starter pages Generate creates for a missing home page
  or section folder. Your preferences (the `dotnet` path, the preview server) are kept in Unity's per-user EditorPrefs.

## What runs

- The **.NET SDK** you installed runs Easy DocFX's build tool, which is in the package (`Tools~/`), and DocFX. They
  run with the .NET CLI's telemetry turned off.
- The **preview server** runs inside the editor while you browse the site. It listens on `localhost` only, serves only
  the output folder, and stops after 30 minutes without requests or when the editor quits. **Preferences > Easy
  DocFX** turns it off.

## Privacy

Easy DocFX collects nothing and sends nothing about you or your project. The downloads above are plain file requests.
The generated site contains only what your profile documents; it is published only if you publish it.
