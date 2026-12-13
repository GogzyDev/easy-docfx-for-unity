# Getting started

Easy DocFX builds a documentation website for your project's C# code with [DocFX](https://dotnet.github.io/docfx/),
from inside the Unity editor. You don't need an IDE.

## Requirements

- Unity 6.6 or newer.
- The [.NET SDK](https://dotnet.microsoft.com/download) 10 or newer, with `dotnet` on the `PATH` the editor starts with.
- DocFX 2.82.0 in the NuGet package cache. In any empty folder, run `dotnet new tool-manifest` and then
  `dotnet tool install docfx --version 2.82.0`. You only do this once per machine.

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
