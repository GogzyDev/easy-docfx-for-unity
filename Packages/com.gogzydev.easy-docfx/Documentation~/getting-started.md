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

`build.log` (**Open log**) says how many of your types and members were documented, and how many the rules added or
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
| Hidden Attributes | `Tooltip` | Attributes left out of the code shown on API pages; an entry also hides the attributes derived from it. |
| Tooltip Handling | Summary Or Remarks | What to do with a field's `[Tooltip]` text: it becomes the summary of a field without one, or is added to its remarks. **None** leaves it out; the settings page warns if it is then hidden too. |

The Unity cross-reference map comes from the [UnityXrefMaps](https://github.com/NormandErwan/UnityXrefMaps) project.
It is about 30 MB per Unity version, downloaded on the first Generate and kept for a month in your user data folder
(`~/.local/share/EasyDocFX` on Linux, `%LOCALAPPDATA%\EasyDocFX` on Windows, `~/Library/Application Support/EasyDocFX`
on macOS) for all your projects. Without a connection the build goes on with the copy it has, or without Unity links
and a warning.

The footer date is read from `site-stamp.json` when a page opens, so regenerating doesn't change every page.

The settings are saved in `ProjectSettings/EasyDocFXSettings.asset`; commit it so your team builds the
same site. Intermediate files stay in `Library/EasyDocFX/`.
