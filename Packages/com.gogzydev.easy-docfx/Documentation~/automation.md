# Automation

## Batchmode

Run generation from a script or a CI job with Unity in batchmode (the project must not be open in an editor):

```
Unity -batchmode -nographics -projectPath <project> -executeMethod EasyDocFX.DocsCommandLine.Generate -logFile -
```

It builds the active profile, logs each stage, and exits Unity with 0 when the site is built, 1 when the build fails
and 2 when the command line is wrong. Batchmode doesn't ask before downloads. Options:

| Option | What it does |
| --- | --- |
| `-profile <name>` | Build this profile instead of the active one. |
| `-outputFolder <folder>` | Write the site here instead of the profile's output folder. |
| `-warningsAsErrors` | Fail when the build has warnings, even if the profile doesn't. |
| `-collectOnly` | Only collect; see below. |

## Collect only

With `-collectOnly`, Unity only writes `Library/EasyDocFX/`: the manifest, copies of the assemblies it refers to from
outside the project, and the build tool. Building the site then needs only the .NET SDK, not Unity, so it can run as a
separate CI step, outside GameCI's container or on another machine with the same project files:

```
dotnet Library/EasyDocFX/tool/EasyDocFX.Tool.dll build --manifest Library/EasyDocFX/manifest.json
```

The build prints its warnings and result, writes `build.log` and `status.json` next to the manifest, and exits with 0
on success and 1 on failure.

## GitHub Actions

The **GitHub Actions Workflow** sample (**Package Manager > Easy DocFX > Samples**) generates the documentation on
every push and publishes it to GitHub Pages, with [GameCI](https://game.ci) collecting and a `dotnet` step building.
Its README says how to set it up.

## Unity CLI

With the [Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli) and the `com.unity.pipeline` package
(1.1 or newer) in the project, these commands drive the open editor:

| Command | What it does |
| --- | --- |
| `unity command docs generate` | Generates and waits, then prints the result. Options: `--profile`, `--output-path`, `--warnings-as-errors`, `--collect-only`, `--timeout` (seconds, default 600). It never shows a dialog: if downloads are needed and not yet allowed, it fails and says so. |
| `unity command docs status` | Whether a build is running, the profiles, and the last build's result. |
| `unity command docs serve` | Serves a profile's site on localhost (`--profile`) and prints its address. |
| `unity command docs doctor` | Runs the Doctor's checks. |

