# Getting started

Easy DocFX builds a documentation website for your project's C# code with [DocFX](https://dotnet.github.io/docfx/),
from inside the Unity editor. You don't need an IDE.

## Requirements

- Unity 6.6 or newer.
- The [.NET SDK](https://dotnet.microsoft.com/download) 10 or newer. Easy DocFX looks for `dotnet` on `PATH` and in
  the folders the .NET installers use; if yours is elsewhere, set its path in **Preferences > Easy DocFX**.
- Internet access for the first Generate on each machine: it downloads DocFX (about 290 MB) through NuGet, so your
  NuGet feeds and proxy settings apply, and the Unity cross-reference map (about 30 MB, see Presentation). Easy DocFX
  asks before the first download. Downloads are shared by all your projects and kept in `EasyDocFX/` in your local
  application data folder (`~/.local/share` on Linux, `%LOCALAPPDATA%` on Windows, `~/Library/Application Support`
  on macOS). Nothing about you or your project is sent anywhere.

## Install

From [OpenUPM](https://openupm.com/packages/com.gogzydev.easy-docfx/), with `openupm add com.gogzydev.easy-docfx`, or in
**Package Manager > + > Install package from git URL** with `https://github.com/GogzyDev/easy-docfx-for-unity.git#upm`
(`#upm` is the latest release; `#0.1.0` pins one).

To try Easy DocFX before setting it up for your project, import the **Getting Started** sample (**Package Manager >
Easy DocFX > Samples**), choose **Tools > Documentation > Samples > Set Up Getting Started**, then **Tools >
Documentation > Generate and Open**. Its README explains what it shows.

## Check your setup

The **Doctor** window (**Tools > Documentation > Doctor**, or the **Doctor** button in **Project Settings > Easy DocFX**)
checks everything Generate needs: the .NET SDK, Easy DocFX's build tool, DocFX, the assemblies to document and the output
folder. Each problem says how to fix it, with a button where one helps. Press **Run checks** after a fix.

The Doctor can also install DocFX ahead of the first Generate, and shows the downloads folder with its size;
**Remove** deletes it, and the next Generate downloads what it needs again.

## Generate the documentation

1. Open **Edit > Project Settings > Easy DocFX** (or **Tools > Documentation > Settings**).
2. Press **Generate**, or use **Tools > Documentation > Generate**.

Generation runs in the background, with its progress in the status bar. You can keep working while it runs,
and script changes don't interrupt it. When it ends, the console shows the result. **Tools > Documentation > Generate
and Open** opens the site once it's built.

To stop a run, use **Cancel** on the settings page, **Tools > Documentation > Cancel Generation**, or the
cancel button in the Background Tasks window.

**Log** (on the settings page, or **Tools > Documentation > Log**) lists the last run's warnings and errors, such as
broken links, unknown cross-references or invalid XML comments. Double-click one to open its file at the line in your
code editor. **Full log** shows everything DocFX printed.

## Browse the documentation

**Open site** on the settings page, or **Tools > Documentation > Open**, opens the site in your browser.

DocFX's pages load their table of contents and search index from the site, which browsers don't allow for pages
opened from disk. So Easy DocFX serves the site with a small web server: it starts when you open the site, listens
on this computer only (`localhost`), serves only the output folder, and stops after 30 minutes without requests or
when the editor quits. Turn it off in **Preferences > Easy DocFX** (sites then open from disk).

To jump to a type's page:

- **Open Documentation** in the Project window's context menu of a script, or in the **⋮** menu of a component or
  ScriptableObject in the Inspector.
- `[DocsHelpURL]` on a class makes the help icon (**?**) of its Inspector header open its page:

  ```csharp
  using EasyDocFX;

  [DocsHelpURL]
  public class Player : MonoBehaviour { }
  ```

  It needs no arguments: the page is found from the script file, which for MonoBehaviours and ScriptableObjects holds
  the class of the same name. `[DocsHelpURL("MyGame.Player")]` opens another page, by its uid. The attribute is in the
  `EasyDocFX` assembly; scripts in an assembly definition need a reference to it. In player builds it does nothing.

Both open the local preview, or the published site when the active profile has a **Site URL**.

## Settings

The settings belong to a **profile**: a complete site configuration, such as "Public API" for users and "Internal"
for the team. One profile is **active**: Generate, Open site and the **Tools > Documentation** menu build it, and so do
batchmode and the Unity CLI unless they name another (see [Automation](#automation)). It is saved with the settings, so
your whole team uses the same one.

**Profile** picks the profile the page shows and edits, for you only; it doesn't change the active profile, which the
list marks "(active)". While you look at another profile, **Set Active** (or **Profiles… > Set Active**) makes it the
active one. **Profiles…** also adds a new profile, duplicates the shown one or deletes it.

| Setting | Default | What it does |
| --- | --- | --- |
| Profile Name | `Default` | The profile's name in the list. |
| Output Folder | `_site` | Where the website is written, relative to the project folder. It is emptied before every build, so Easy DocFX only uses a new or empty folder, or one it made before. |
| Site Title | Product name | Shown in the navbar and the browser tab. |
| Site URL | None | Where the site is published, e.g. `https://me.github.io/my-game/`. Open Documentation and `[DocsHelpURL]` open pages there instead of the local preview. |
| Warnings As Errors | Off | Fail the build when it has warnings, such as broken links, so CI catches them. The site is still written. |

### What to document

| Setting | Default | What it does |
| --- | --- | --- |
| Assemblies | `Assembly-CSharp` | The assemblies to document. Pick an assembly definition asset (**Definition**), or type the name of an assembly that has none (**Name**), such as `Assembly-CSharp` for scripts outside assembly definitions. **Add Compiled Assembly…** lists every assembly Unity compiles. Entries Unity doesn't compile are skipped with a warning. |
| API Scope | Public | The lowest visibility documented: **Public**, **Protected** (adds protected and protected internal), **Internal** (adds internal and private protected) or **Private** (everything). |
| Explicit Interface Implementations | On | Documents members such as `void IService.Run()` whenever their interface is documented. |
| Add Defines | None | Scripting defines added to the editor's, to document code under `#if` for them. |
| Remove Defines | None | Scripting defines removed from the editor's. Remove `UNITY_EDITOR` to leave out editor-only code. |
| Rules | See below | Include and exclude rules on top of the API scope. |

Easy DocFX compiles your code with the editor's scripting defines, so code inside `#if UNITY_EDITOR` is documented
unless you remove that define.

### Rules

Each rule has a checkbox to switch it on or off, then four parts:

- **Include** documents what the API scope leaves out. **Exclude** leaves out what matches, and always wins over
  include rules and the scope.
- **Match by**, and the value it compares:
  - **Attribute**: an attribute's short or full name, with or without the `Attribute` suffix. Attributes derived
    from it match too, so `PropertyAttribute` matches `[Tooltip]` and `[Range]`. Add constructor arguments to match
    only those: `EditorBrowsable(Never)`.
  - **Namespace**: a namespace and every namespace inside it. `*` matches any text.
  - **Name Pattern**: a type or member name, or a full name such as `MyGame.Player.Jump`. `*` matches any text, `?`
    one character.
  - **Source Path**: files relative to the project folder, such as `Assets/Scripts/Debug/**`. `*` stays within a
    folder and `**` crosses folders; a pattern without `/` matches file names in any folder, such as `*.g.cs`. A type
    or member matches when all the files that declare it do.
- **Applies to**: types, members or both. Leaving out a type leaves out its members, and include rules on members
  only take effect in types that are documented.

The default rules, which you can switch off or delete:

| Rule | Why |
| --- | --- |
| Include, Attribute, `UnityEngine.SerializeField`, Members | Private fields the Inspector shows. |
| Include, Attribute, `UnityEngine.SerializeReference`, Members | The same, for managed references. |
| Exclude, Attribute, `System.CodeDom.Compiler.GeneratedCode`, Both | Code made by generators. |
| Exclude, Attribute, `System.Runtime.CompilerServices.CompilerGenerated`, Both | Code made by the compiler. |
| Exclude, Source Path, `*.g.cs`, Both | Generator output without an attribute. |
| Exclude, Attribute, `System.ComponentModel.EditorBrowsable(Never)`, Both | APIs hidden from code completion. |

The full log (**Log > Full log**) says how many of your types and members were documented, and how many the rules added or
removed.

### Site content

| Setting | Default | What it does |
| --- | --- | --- |
| Home Page | `Docs/index.md` | The Markdown page the site opens on, relative to the project. Name it `index.md`. If it doesn't exist, the next Generate creates it with links to the sections. Leave it empty for a generated page. |
| Sections | API | The navbar, in order. **API** is the generated reference; **Folder** sections are Markdown pages from a folder. Rename, reorder or remove any of them. A missing folder is created with a starter `index.md` on the next Generate. |

Each section's URL folder comes from its name: "Release Notes" becomes `release-notes/`.

Easy DocFX writes the table of contents of each folder section, so adding a page is only adding a `.md` file:

- A page's entry is named after its first heading.
- The section's `index.md` comes first and opens when you click the section in the navbar.
- A subfolder becomes a group, named after its `index.md`'s heading (which the group then opens), or else after the
  folder name.
- An `order.yml` in any folder lists names to show first, in that order, one `- name` per line, with or without `.md`.
  Everything else follows alphabetically.
- A `toc.yml` in a folder is used as written instead, for that folder and everything in it.

Generated tables of contents stay in `Library/EasyDocFX/`; Easy DocFX never writes into your folders, except to create
missing starter files. Images and other files in a section folder are published with its pages.

Link between pages with relative paths to the `.md` files, as you would on GitHub: `[Setup](../Manual/setup.md)`.
Link to API pages with `xref` and the type's full name, `[Player](xref:MyGame.Player)`, and to the API's first page
with `xref:easydocfx-api`.

### Presentation

These settings change how pages look and what API pages show, never which types and members are documented.

| Setting | Default | What it does |
| --- | --- | --- |
| Logo, Favicon | DocFX's | Images for the navbar and the browser tab, relative to the project. |
| Footer Text | `Generated on {date}` | HTML at the bottom of every page. `{date}` is the generation date, `{version}` the version in Player Settings and `{unityVersion}` the editor's. Empty shows "Made with docfx". |
| Page Elements | Everything | The parts of each page to show: search, navbar, breadcrumbs, table of contents, its filter, the right rail and next/previous links. |
| Source Links | On | "View source" and "Edit this page" links to the git repository the project is in. **Repository URL** and **Repository Branch** point them elsewhere, e.g. at a public mirror; empty reads both from git. |
| Inheritance Lists | Implementers | Lists of related types: none, the types implementing an interface (on its page), or those plus the types derived from a class. |
| Inherited Members | From Documented Types | **All** also lists the dozens of members every MonoBehaviour inherits from `Object` and `Component`. |
| Cross-References | Unity | Other sites' APIs to link to. **Unity** links Unity types to the Scripting Reference for your Unity version; **URL** and **File** take another DocFX site's `xrefmap.yml`. |
| Custom CSS/JS | None | A folder, relative to the project, whose `main.css` and `main.js` are added to every page. Other files in it are published next to them, in the site's `public/` folder, so `main.css` can use them by relative path. `main.js` is a module; its default export configures DocFX's template. |
| Hidden Attributes | `Tooltip`, `DocsHelpURL` | Attributes left out of the code shown on API pages; an entry also hides the attributes derived from it. |
| Tooltip Handling | Summary Or Remarks | What to do with a field's `[Tooltip]` text: it becomes the summary of a field without one, or is added to its remarks. **None** leaves it out; the settings page warns if it is then hidden too. |

The Unity cross-reference map comes from the [UnityXrefMaps](https://github.com/NormandErwan/UnityXrefMaps) project.
It is about 30 MB per Unity version, downloaded on the first Generate and kept for a month in your user data folder
(`~/.local/share/EasyDocFX` on Linux, `%LOCALAPPDATA%\EasyDocFX` on Windows, `~/Library/Application Support/EasyDocFX`
on macOS) for all your projects. Without a connection the build goes on with the copy it has, or without Unity links
and a warning.

The footer date is read from `site-stamp.json` when a page opens, so regenerating doesn't change every page.

The settings are saved in `ProjectSettings/EasyDocFXSettings.asset`; commit it so your team builds the
same site. Intermediate files stay in `Library/EasyDocFX/`.

## Scripting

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

## Automation

### Batchmode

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

### Collect only

With `-collectOnly`, Unity only writes `Library/EasyDocFX/`: the manifest, copies of the assemblies it refers to from
outside the project, and the build tool. Building the site then needs only the .NET SDK, not Unity, so it can run as a
separate CI step, outside GameCI's container or on another machine with the same project files:

```
dotnet Library/EasyDocFX/tool/EasyDocFX.Tool.dll build --manifest Library/EasyDocFX/manifest.json
```

The build prints its warnings and result, writes `build.log` and `status.json` next to the manifest, and exits with 0
on success and 1 on failure.

### GitHub Actions

The **GitHub Actions Workflow** sample (**Package Manager > Easy DocFX > Samples**) generates the documentation on
every push and publishes it to GitHub Pages, with [GameCI](https://game.ci) collecting and a `dotnet` step building.
Its README says how to set it up.

### Unity CLI

With the [Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli) and the `com.unity.pipeline` package
(1.1 or newer) in the project, these commands drive the open editor:

| Command | What it does |
| --- | --- |
| `unity command docs generate` | Generates and waits, then prints the result. Options: `--profile`, `--output-path`, `--warnings-as-errors`, `--collect-only`, `--timeout` (seconds, default 600). It never shows a dialog: if downloads are needed and not yet allowed, it fails and says so. |
| `unity command docs status` | Whether a build is running, the profiles, and the last build's result. |
| `unity command docs serve` | Serves a profile's site on localhost (`--profile`) and prints its address. |
| `unity command docs doctor` | Runs the Doctor's checks. |

