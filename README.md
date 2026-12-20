<h1 align="center">Easy DocFX for Unity</h1>

<p align="center">
  A documentation website for your Unity project's C# API and Markdown pages, generated with
  <a href="https://dotnet.github.io/docfx/">DocFX</a> from Project Settings, batchmode or CI. No IDE needed.
</p>

<p align="center">
  <a href="https://openupm.com/packages/com.gogzydev.easy-docfx/"><img alt="OpenUPM" src="https://img.shields.io/npm/v/com.gogzydev.easy-docfx?label=openupm&registry_uri=https://package.openupm.com"></a>
  <img alt="Unity 6.6+" src="https://img.shields.io/badge/unity-6.6%2B-blue">
  <a href="https://github.com/GogzyDev/easy-docfx-for-unity/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/GogzyDev/easy-docfx-for-unity/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/GogzyDev/easy-docfx-for-unity/blob/main/LICENSE.md"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-green"></a>
</p>

<p align="center">
  <a href="https://gogzydev.github.io/easy-docfx-for-unity/"><b>Documentation</b></a> ·
  <a href="#install">Install</a> ·
  <a href="https://github.com/GogzyDev/easy-docfx-for-unity/blob/main/Packages/com.gogzydev.easy-docfx/CHANGELOG.md">Changelog</a>
</p>

![A generated API page for a sample game, Lanternfall](https://raw.githubusercontent.com/GogzyDev/easy-docfx-for-unity/main/.github/images/site_ss.png)

## Features

- **One click:** Project Settings > Easy DocFX > Generate, then browse the site from a local preview server.
- **Choose what to document:** assemblies, API scope, include and exclude rules. Serialized private fields are in and
  generated code is out by default.
- **Pages with the API:** folders of Markdown become sections with generated tables of contents.
- **Unity-aware:** `[Tooltip]` texts as summaries, links to the Unity Scripting Reference, branding and footer tokens.
- **In the editor:** Open Documentation for scripts and components, and `[DocsHelpURL]` for the Inspector's help button.
- **Automation:** profiles, a batchmode entry point, Unity CLI commands, and a GitHub Actions sample that publishes to
  GitHub Pages.
- **Extensible:** a scripting API and events, so other tools can generate, add profiles or write pages into the site.

## Configured in Project Settings

Everything lives in one settings page: which assemblies and members to document, which Markdown folders become
sections, and how the site looks.

<table>
  <tr>
    <td width="50%"><img alt="Choosing assemblies and include and exclude rules" src="https://raw.githubusercontent.com/GogzyDev/easy-docfx-for-unity/main/.github/images/config1_ss.png"></td>
    <td width="50%"><img alt="Site content, branding and cross-references" src="https://raw.githubusercontent.com/GogzyDev/easy-docfx-for-unity/main/.github/images/config2_ss.png"></td>
  </tr>
</table>

The screenshots come from Lanternfall, a small fictional game in `Assets/Showcase/`. Open this repository in Unity and
generate its **Showcase** profile to get the same site.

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
[Third Party Notices](https://github.com/GogzyDev/easy-docfx-for-unity/blob/main/Packages/com.gogzydev.easy-docfx/Third%20Party%20Notices.md).

## Contributing

The package lives in `Packages/com.gogzydev.easy-docfx/`; the repository root is the Unity project used to develop it.
See [CONTRIBUTING](https://github.com/GogzyDev/easy-docfx-for-unity/blob/main/.github/CONTRIBUTING.md) for setup,
layout and conventions.
