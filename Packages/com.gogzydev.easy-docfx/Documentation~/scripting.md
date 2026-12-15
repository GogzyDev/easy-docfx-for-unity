# Scripting

Editor code can start generation, react to it and add its own pages. The API is in the `EasyDocFX.Editor` assembly;
scripts in an assembly definition need a reference to it.

## Events

`EasyDocFXEvents` lets editor code act around generation, for example to copy the site somewhere or post a
notification:

| Event | Raised |
| --- | --- |
| `GenerationStarting` | Before the settings are read, with the name of the profile being built, so pages a handler writes into a section's folder are built. A handler that calls `Fail(message)` stops the run, which ends as failed with that message. |
| `ManifestWritten` | With the profile's name and the path of the manifest (JSON) the build reads, before the build starts. A handler may change it. |
| `GenerationFinished` | When a run ends, with its `GenerationResult`: the profile, the state (succeeded, failed, cancelled), a message, warning and error counts, the site folder and the log file. |

A build continues across script reloads, so subscribe from an `[OnCodeLoaded]` method (Unity's code lifecycle
attributes need the class to be `partial`):

```csharp
using EasyDocFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

static partial class DocsNotifications
{
    [OnCodeLoaded]
    static void Subscribe()
    {
        EasyDocFXEvents.GenerationFinished += result => Debug.Log($"Docs {result.State}: {result.SiteFolder}");
    }
}
```

An exception in a handler is logged and doesn't stop the build; call `Fail` to stop it.

## Generating from code

`EasyDocFXGenerator` starts generation from code. Pass a profile's name to build it without changing the active
profile; leave it out for the active one. An unknown name throws `ArgumentException`.

| Member | What it does |
| --- | --- |
| `Generate(profile)` | Starts a build in the background; `GenerationFinished` reports the result. Returns false if it couldn't start, with the reason in the console. |
| `GenerateAndWait(profile)` | Builds and returns the `GenerationResult`. The editor is blocked meanwhile, with a progress bar that can cancel. |
| `Cancel()` | Stops the running build. |
| `GetProfile(profile)` | A read-only copy of a profile's name, assemblies, home page, output folder, Site URL and sections, e.g. to check that a section reads the folder your tool writes to. |
| `AddProfile(name, assemblies, homePage, sections)` | Adds a profile, with defaults for the other settings; `SectionInfo.Api()` and `SectionInfo.FromFolder(name, folder)` make the sections. The **Getting Started** sample uses it. |
| `Profiles`, `ActiveProfile`, `IsRunning` | The profile names, the active one's name (set it to make another profile active for everyone), and whether a build is running. |

## Writing pages from another tool

A tool that writes Markdown, such as one that documents assets, can add its pages to the site without Easy DocFX
knowing about it:

1. The tool writes its pages into a folder, and a profile has a **Folder** section that reads the same folder. The
   path is set in both places; nothing links them.
2. The tool subscribes to `GenerationStarting` and writes its pages there, so every Generate, batchmode run and CLI
   command builds the current ones. If it can't, it calls `Fail` with the reason, so the site isn't built with stale
   pages.
3. Optionally, it calls `GetProfile(args.Profile)` and warns when no section's folder is its own, for example in its
   settings.

```csharp
using System.IO;
using System.Linq;
using EasyDocFX;
using Unity.Scripting.LifecycleManagement;

static partial class AssetPagesExport
{
    const string k_Folder = "Docs/Assets";

    [OnCodeLoaded]
    static void Subscribe() => EasyDocFXEvents.GenerationStarting += Export;

    [OnCodeUnloading]
    static void Unsubscribe() => EasyDocFXEvents.GenerationStarting -= Export;

    static void Export(GenerationStartingEventArgs args)
    {
        ProfileInfo profile = EasyDocFXGenerator.GetProfile(args.Profile);
        bool shown = profile.Sections.Any(section =>
            section.Kind == SectionKind.Folder && Path.GetFullPath(section.Folder) == Path.GetFullPath(k_Folder));
        if (!shown)
        {
            return; // This profile doesn't show the pages.
        }

        // TryWritePages stands for the tool's own export.
        if (!TryWritePages(k_Folder, out string error))
        {
            args.Fail($"The asset pages couldn't be written: {error}");
        }
    }
}
```

What the section does with the folder:

- Every `.md` file is a page. The table of contents follows the folder structure, with `order.yml` for order, unless
  the folder has a `toc.yml`, which is used as written: write one to control the order and nesting yourself.
- Images and other files are published next to the pages, so pages can show them by relative path.
- Links to the API use `xref` and the type's uid, as in [Site content](settings.md#site-content).
- Write the folder outside `Assets/`, such as `Docs/Assets`, so Unity doesn't import the generated files.

Easy DocFX only reads the folder. It never deletes files there, so remove pages your tool no longer writes.
