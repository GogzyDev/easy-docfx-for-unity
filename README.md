# Easy DocFX for Unity

Generate a documentation website for your Unity project's C# API and Markdown pages with
[DocFX](https://dotnet.github.io/docfx/), from Project Settings, batchmode or CI. No IDE needed.

- **One click:** Project Settings > Easy DocFX > Generate, then browse the site from a local preview server.
- **Choose what to document:** assemblies, API scope, include and exclude rules. Serialized private fields are in and
  generated code is out by default.
- **Pages with the API:** folders of Markdown become sections with generated tables of contents.
- **Unity-aware:** `[Tooltip]` texts as summaries, links to the Unity Scripting Reference, branding and footer tokens.
- **In the editor:** Open Documentation for scripts and components, and `[DocsHelpURL]` for the Inspector's help button.
- **Automation:** profiles, a batchmode entry point, Unity CLI commands, and a GitHub Actions sample that publishes to
  GitHub Pages.
- **Extensible:** a scripting API and events, so other tools can generate, add profiles or write pages into the site.

## Requirements

- Unity 6.6 or newer.
- The [.NET SDK](https://dotnet.microsoft.com/download) 10 or newer.
- Internet access for the first generation on each machine: Easy DocFX asks, then downloads DocFX (about 290 MB) and
  the Unity cross-reference map (about 30 MB) into a per-user folder. Nothing about you or your project is sent.

## Install

From [OpenUPM](https://openupm.com/packages/com.gogzydev.easy-docfx/):

```
openupm add com.gogzydev.easy-docfx
```

Or in **Package Manager > + > Install package from git URL**:

```
https://github.com/GogzyDev/easy-docfx-for-unity.git#upm
```

Add `#<version>` instead of `#upm` to pin a release, such as `#1.0.0`.

## Get started

Open **Project Settings > Easy DocFX** and press **Generate**. To try it first, import the **Getting Started** sample
from the Package Manager and follow its README. The [documentation](https://gogzydev.github.io/easy-docfx-for-unity/)
covers the settings, scripting, CI and troubleshooting.

## License

MIT. Easy DocFX downloads DocFX and UnityXrefMaps on first use; see
[Third Party Notices](Packages/com.gogzydev.easy-docfx/Third%20Party%20Notices.md).

## Contributing

The package lives in `Packages/com.gogzydev.easy-docfx/`; the repository root is the Unity project used to develop it.
See [CONTRIBUTING](.github/CONTRIBUTING.md) for setup, layout and conventions.
