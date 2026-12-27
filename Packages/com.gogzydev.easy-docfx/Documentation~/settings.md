# Settings

The settings belong to a **profile**: a complete site configuration, such as "Public API" for users and "Internal"
for the team. One profile is **active**: Generate, Open site and the **Tools > Documentation** menu build it, and so do
batchmode and the Unity CLI unless they name another (see [Automation](automation.md)). It is saved with the settings, so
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

## What to document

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

## Rules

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
- **Applies to**: types, members or both. Leaving out a type leaves out its members and nested types, and include
  rules on them only take effect in types that are documented.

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

## Site content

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
Link to API pages with `xref` and the page's uid, `[Player](xref:MyGame.Player)`, and to the API's first page with
`xref:easydocfx-api`. A type's uid is its full name; a type outside any namespace gets the prefix `Global.`
(`xref:Global.Player`). The site's `xrefmap.yml` lists every uid. A page can have its own uid, set in its front matter:

```
---
uid: setup-guide
---
```

## Presentation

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
It is about 30 MB per Unity version, downloaded on the first Generate and refreshed after a month (see
[Downloads and data](downloads-and-data.md)). Without a connection the build goes on with the copy it has, or without
Unity links and a warning.

The footer date is read from `site-stamp.json` when a page opens, so regenerating doesn't change every page.

The settings are saved in `ProjectSettings/EasyDocFXSettings.asset`; commit it so your team builds the
same site. Intermediate files stay in `Library/EasyDocFX/`.

