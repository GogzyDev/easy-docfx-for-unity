# Help links

Unity shows a help icon in the header of each component and asset in the Inspector. With `[DocsHelpURL]` on a
class, that icon opens the class's page in this site:

```csharp
[DocsHelpURL]
public class Spinner : MonoBehaviour { }
```

The page comes from the local preview, or from the published site when the active profile has a **Site URL**. Pass
a uid to open another page, as `SpinSettings` does.

The attribute is hidden on API pages by default; the **Hidden Attributes** setting controls that.
