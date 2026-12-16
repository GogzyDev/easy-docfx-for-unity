# Contributing to Easy DocFX for Unity

Thanks for your interest in improving Easy DocFX. This guide covers how to set up the project,
how it's organised, and the conventions pull requests should follow.

## Prerequisites

- Unity 6.6 (6000.6.x)
- .NET SDK 10 or newer
- Git
- Optional: the [Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli), to drive the open
  Editor from a terminal (the project includes the `com.unity.pipeline` package for this)

## Getting started

1. Fork and clone the repository.
2. Build the .NET tool into the package: `Tooling/publish-tool.sh` (or `Tooling/publish-tool.ps1` on Windows).
3. Open the repository root as a project in Unity 6.6.
4. Open **Project Settings > Easy DocFX** and press **Generate**. It documents `Assets/TestFixtures/` into `_site/`
   (the first run downloads DocFX, about 290 MB).

## Repository layout

The repository root is a Unity project used for development. Only the package folder ships; at
release, CI copies it onto the `upm` branch.

```
Packages/com.gogzydev.easy-docfx/   the package
  Editor/                           EasyDocFX.Editor assembly (the package's editor code)
  Runtime/                          EasyDocFX assembly: [DocsHelpURL] only, the one runtime type
  Tests/Editor/                     EasyDocFX.Editor.Tests (EditMode tests)
  Documentation~/                   user documentation, shipped with the package
  Samples/                          becomes Samples~ in releases; keep the name Samples here
  Tools~/                           built tool output (generated, not committed on main)
Assets/TestFixtures/                a small assembly and pages used by end-to-end tests
Tooling/                            .NET solution: EasyDocFX.Tool and EasyDocFX.Tool.Tests
Tooling/release/                    the release script semantic-release runs (see .releaserc.json)
.github/workflows/                  CI, release and docs workflows
```

## How it works

Generation runs in two stages:

1. **Collect** (inside Unity): reads the settings and `CompilationPipeline`, and writes `manifest.json`
   to `Library/EasyDocFX/`.
2. **Build** (`EasyDocFX.Tool`, run with `dotnet`): writes a project file per assembly and `docfx.json`,
   applies filters and enrichments, runs DocFX, and writes `build.log` and `status.json` to
   `Library/EasyDocFX/`. DocFX isn't shipped: on first use the tool installs the pinned `docfx` package
   (`dotnet tool install --tool-path`) into a per-user folder, `<local app data>/EasyDocFX/docfx/<version>`,
   and loads it from there. Its version is `DocfxVersion` in `EasyDocFX.Tool.csproj`; after changing it, run
   the tool tests, whose end-to-end test covers the DocFX internals the tool relies on.

The editor button, the batchmode entry point and the Unity CLI commands all call the same internal API.
`.github/workflows/docs.yml` builds the package's own documentation (the **Package** profile) with the package's GitHub
Actions sample; keep the two in step.

Design rules:

- The editor side stays thin; logic belongs in the tool. `EasyDocFX.Tool` never references Unity assemblies.
- The manifest has a `schemaVersion`. Any format change bumps it and updates both sides and their tests.
- All intermediate files go under `Library/EasyDocFX/`. Only the generated site goes where the user points it.
- The tool's output is never piped into Unity during a build; the editor reads the log and status files, so a
  domain reload can't break a running build. Short checks the editor waits for (`check`, `dotnet --list-sdks`)
  are the only commands whose output it reads.
- Unity CLI commands live in `Editor/Pipeline/` (`EasyDocFX.Editor.Pipeline`), which compiles only when the project
  has `com.unity.pipeline` (a `versionDefines` symbol in its `defineConstraints`). `com.unity.pipeline` is never a
  package dependency, and the commands stay thin: they call the same code as the editor and batchmode.
- Every Unity-specific behaviour is an optional setting with a sensible default.
- The minimum Unity version is 6000.6.

## Building and testing

```
dotnet build Tooling/EasyDocFX.Tooling.sln
dotnet test  Tooling/EasyDocFX.Tooling.sln
```

Unity EditMode tests: use the Test Runner window, or batchmode with the project closed:

```
<Unity> -batchmode -nographics -projectPath . -runTests -testPlatform EditMode \
        -testResults Temp/TestResults.xml -logFile -
```

Where tests go:

- Logic: unit tests in `EasyDocFX.Tool.Tests`.
- Collect stage, settings and editor behaviour: `EasyDocFX.Editor.Tests`.
- End-to-end: document `Assets/TestFixtures/` and assert on the generated metadata, not on HTML layout.

## Code style

`.editorconfig` holds the formatting and naming rules; most IDEs apply it automatically. In short:

- Fields: `m_Name` for instance, `s_Name` for static, `k_Name` for private constants, `UPPER_SNAKE` for
  other constants, `PascalCase` for public fields (including the JSON data classes, whose field names are
  the JSON keys). Braces on their own line, always used.
- `var` only when the type is written on the same line.
- Code that runs when scripts load or unload uses Unity's code lifecycle attributes (`[OnCodeLoaded]`,
  `[OnCodeUnloading]`, …) on `partial` types, never `[InitializeOnLoad]` or `AssemblyReloadEvents`: those go away
  with CoreCLR. An `[OnCodeUnloading]` method removes every editor callback its type added.
- Package code uses block-scoped namespaces (Unity's C# has no file-scoped ones); the tool uses file-scoped.
- Types are `internal` and classes `sealed` unless they're meant to be used or extended from outside.
- Editor UI uses UI Toolkit. Styling goes in `Editor/Styles/*.uss`, loaded with `PackageStyles`; code only names
  classes (`WithClass`) and toggles `display` for state.
- Every type gets a `<summary>` that says why it exists, not only what it does. Messages say what went
  wrong and how to fix it.

## Unity file rules

- Every file and folder under `Assets/` and `Packages/` (except folders ending in `~`) needs the
  `.meta` file Unity generates. Commit `.meta` files together with their assets, and move or delete
  them together. Never write GUIDs by hand.
- Don't commit changes to `ProjectSettings/` unless your change needs them.
- The project makes no player builds, so it has no platform toolchain packages. On Linux, Unity adds
  `com.unity.sdk.linux-x86_64` and `com.unity.toolchain.linux-x86_64-linux` on its own unless you untick
  **Project Settings > Toolchain Management > Install toolchain package automatically** (a per-user
  setting) or set `UNITY_DISABLE_LINUX_AUTO_TOOLCHAIN_INSTALLATION`. Don't commit them.

## Commits and pull requests

- Use [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `fix:`, `docs:`, `test:`,
  `refactor:`, `chore:`, `ci:`; add `!` for breaking changes. Versions and the changelog are generated
  from commit messages.
- Give the pull request a Conventional Commit title, such as `fix: keep the preview server on localhost`: a squash
  merge uses it as the commit subject.
- Keep pull requests focused. Include tests, and update `Documentation~/` when user-visible behaviour changes.
- Open an issue first for larger changes or new dependencies.
- Releases, tags and the `upm` branch are handled by CI only. A maintainer starts **Actions > Release** on `main`:
  semantic-release picks the version from the commit messages since the last `v*` tag (`feat:` a minor, `fix:` a
  patch, breaking changes a major), updates `package.json` and `CHANGELOG.md` on `main` and tags it
  `v<version>`. `Tooling/release/upm.sh` then adds a commit with the package at its root (the built tool in, `Samples`
  renamed to `Samples~`, tests out) to the `upm` branch, tags it `<version>` for OpenUPM and git URLs, and creates the
  GitHub Release. The documentation site is rebuilt for each release.

## License

By contributing, you agree that your contributions are licensed under the repository's MIT license.
