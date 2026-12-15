# Getting Started

A small project to try Easy DocFX on: two documented scripts, a few Markdown pages, and an editor script that
reacts to generation.

1. Choose **Tools > Documentation > Samples > Set Up Getting Started**. It adds a "Getting Started" profile that
   documents this sample and makes it the active one.
2. Choose **Tools > Documentation > Generate and Open**. The first run asks before it downloads DocFX.
3. Browse the site. Then add a **Spinner** component to a GameObject and click the help icon in its Inspector header:
   it opens the component's page.

What's inside:

| Folder | Content |
| --- | --- |
| `Runtime/` | `Spinner` and `SpinSettings`: XML comments, tooltips and `[DocsHelpURL]`. |
| `Pages/` | The home page and a Guides section, with `order.yml` and a page linked by uid. |
| `Editor/GettingStartedSetup.cs` | Adds the profile with `EasyDocFXGenerator.AddProfile`. |
| `Editor/DocsEventsExample.cs` | Subscribes to `EasyDocFXEvents`, and stops a run with `Fail` when the pages are missing. |

The profile's settings are in **Project Settings > Easy DocFX**. To go back to your own site, pick your profile
there and press **Set Active**; delete the "Getting Started" profile with **Profiles... > Delete**.
