# Getting started

Easy DocFX builds a documentation website for your project's C# code with [DocFX](https://dotnet.github.io/docfx/),
from inside the Unity editor. You don't need an IDE.

## Requirements

- Unity 6.6 or newer.
- The [.NET SDK](https://dotnet.microsoft.com/download) 10 or newer. Easy DocFX looks for `dotnet` on `PATH` and in
  the folders the .NET installers use; if yours is elsewhere, set its path in **Preferences > Easy DocFX**.
- Internet access for the first Generate on each machine: it downloads DocFX (about 290 MB) through NuGet, so your
  NuGet feeds and proxy settings apply. DocFX is shared by all your projects and kept in `EasyDocFX/docfx/` in your
  local application data folder (`~/.local/share` on Linux, `%LOCALAPPDATA%` on Windows,
  `~/Library/Application Support` on macOS).

## Check your setup

The **Doctor** window (**Tools > Documentation > Doctor**, or the **Doctor** button in **Project Settings > Easy DocFX**)
checks everything Generate needs: the .NET SDK, Easy DocFX's build tool, DocFX, the assemblies to document and the output
folder. Each problem says how to fix it, with a button where one helps. Press **Run checks** after a fix.

## Generate the documentation

1. Open **Edit > Project Settings > Easy DocFX** (or **Tools > Documentation > Settings**).
2. Press **Generate**, or use **Tools > Documentation > Generate**.

Generation runs in the background, with its progress in the status bar. You can keep working while it runs,
and script changes don't interrupt it. When it ends, the console shows the result. **Open site** opens the
website in your browser, and **Open log** shows DocFX's full output.

To stop a run, use **Cancel** on the settings page, **Tools > Documentation > Cancel Generation**, or the
cancel button in the Background Tasks window.

## Settings

| Setting | Default | What it does |
| --- | --- | --- |
| Output Folder | `_site` | Where the website is written, relative to the project folder. It is emptied before every build, so Easy DocFX only uses a new or empty folder, or one it made before. |
| Site Title | Product name | Shown in the navbar and the browser tab. |
| Assemblies | `Assembly-CSharp` | The assemblies to document. Pick an assembly definition asset (**Definition**), or type the name of an assembly that has none (**Name**), such as `Assembly-CSharp` for scripts outside assembly definitions. Entries Unity doesn't compile are skipped with a warning. |

Code inside `#if UNITY_EDITOR` is documented, because Easy DocFX uses the editor's scripting defines.

The settings are saved in `ProjectSettings/EasyDocFXSettings.asset`; commit it so your team builds the
same site. Intermediate files stay in `Library/EasyDocFX/`.
