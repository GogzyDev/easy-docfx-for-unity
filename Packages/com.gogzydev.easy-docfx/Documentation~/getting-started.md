# Getting started

Easy DocFX builds a documentation website for your project's C# code with [DocFX](https://dotnet.github.io/docfx/),
from inside the Unity editor. You don't need an IDE.

## Requirements

- Unity 6.6 or newer.
- The [.NET SDK](https://dotnet.microsoft.com/download) 10 or newer. Easy DocFX looks for `dotnet` on `PATH` and in
  the folders the .NET installers use; if yours is elsewhere, set its path in **Preferences > Easy DocFX**.
- Internet access for the first Generate on each machine: Easy DocFX asks, then downloads DocFX (about 290 MB) and
  the Unity cross-reference map (about 30 MB) into a per-user folder shared by all your projects. Nothing about you or
  your project is sent anywhere. [Downloads and data](downloads-and-data.md) has the details.

## Install

From [OpenUPM](https://openupm.com/packages/com.gogzydev.easy-docfx/), with `openupm add com.gogzydev.easy-docfx`, or in
**Package Manager > + > Install package from git URL** with `https://github.com/GogzyDev/easy-docfx-for-unity.git#upm`
(`#upm` is the latest release; `#1.0.0` pins one).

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

## Next

- [Settings](settings.md): profiles, what to document, sections and presentation.
- [Scripting](scripting.md): events, generating from code, and writing pages from another tool.
- [Automation](automation.md): batchmode, CI and the Unity CLI.
- [Troubleshooting](troubleshooting.md): what to do when Generate fails.
