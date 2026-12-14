using System.Net;
using System.Runtime.CompilerServices;
using Docfx.Common;
using Docfx.DataContracts.ManagedReference;
using Microsoft.CodeAnalysis;

namespace EasyDocFX.Tool;

/// <summary>
/// Changes the API YAML DocFX extracted, before the site is built, for what DocFX has no option for: Unity's
/// <c>[Tooltip]</c> texts, inherited members only from documented types (otherwise every MonoBehaviour lists
/// dozens from Object and Component), which type lists to keep, and the repository the source links point at.
/// </summary>
internal sealed class ApiPages(Manifest manifest)
{
    private const string k_YamlMime = "YamlMime:ManagedReference";
    private const string k_TooltipAttribute = "UnityEngine.TooltipAttribute";

    private readonly Dictionary<string, string> m_Tooltips = new(StringComparer.Ordinal);

    /// <summary>Called for every symbol DocFX reads; keeps the tooltip texts, which the YAML doesn't have.</summary>
    public void Observe(ISymbol symbol)
    {
        if (manifest.TooltipHandling == TooltipHandling.None)
        {
            return;
        }

        AttributeData? tooltip = symbol.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass?.ToDisplayString() == k_TooltipAttribute);
        if (tooltip is { ConstructorArguments: [{ Value: string text }, ..] } && !string.IsNullOrWhiteSpace(text) && symbol.GetDocumentationCommentId() is { } id)
        {
            lock (m_Tooltips)
            {
                m_Tooltips[id] = text;
            }
        }
    }

    /// <summary>Rewrites the pages in the API folder; returns one line for the log.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public string Rewrite(string apiFolder)
    {
        var pages = Directory.EnumerateFiles(apiFolder, "*.yml")
            .Where(IsManagedReference)
            .Select(path => (Path: path, Page: YamlUtility.Deserialize<PageViewModel>(path)))
            .ToList();
        var documented = pages.SelectMany(entry => entry.Page.Items).Select(item => item.Uid).ToHashSet(StringComparer.Ordinal);

        int tooltips = 0;
        int inherited = 0;
        foreach ((string path, PageViewModel page) in pages)
        {
            // A member of a constructed generic base (Base{T}.Member) counts as documented through its definition.
            var definitions = (page.References ?? [])
                .Where(reference => reference.Uid != null && reference.Definition != null)
                .GroupBy(reference => reference.Uid)
                .ToDictionary(group => group.Key, group => group.First().Definition, StringComparer.Ordinal);
            foreach (ItemViewModel item in page.Items)
            {
                tooltips += AddTooltip(item) ? 1 : 0;
                inherited += FilterInheritedMembers(item, uid => documented.Contains(uid) || (definitions.TryGetValue(uid, out string? definition) && documented.Contains(definition)));
                FilterTypeLists(item);
                OverrideRepository(item.Source);
                OverrideRepository(item.Documentation);
            }

            YamlUtility.Serialize(path, page, k_YamlMime);
        }

        return $"Added {tooltips} [Tooltip] text(s); left out {inherited} inherited member(s) of types outside the site.";
    }

    private bool AddTooltip(ItemViewModel item)
    {
        if (item.CommentId == null || !m_Tooltips.TryGetValue(item.CommentId, out string? tooltip))
        {
            return false;
        }

        string text = WebUtility.HtmlEncode(tooltip);
        if (string.IsNullOrWhiteSpace(item.Summary))
        {
            item.Summary = $"<p>{text}</p>";
        }
        else
        {
            item.Remarks = $"{item.Remarks}<p><strong>Inspector tooltip:</strong> {text}</p>";
        }

        return true;
    }

    private int FilterInheritedMembers(ItemViewModel item, Func<string, bool> isDocumented)
    {
        if (manifest.InheritedMembers == InheritedMembers.All || item.InheritedMembers is not { Count: > 0 } inherited)
        {
            return 0;
        }

        List<string> kept = inherited.Where(isDocumented).ToList();
        item.InheritedMembers = kept.Count > 0 ? kept : null;
        return inherited.Count - kept.Count;
    }

    /// <summary>DocFX lists an interface's implementers in the same field as a class's derived types.</summary>
    private void FilterTypeLists(ItemViewModel item)
    {
        bool keep = manifest.InheritanceLists switch
        {
            InheritanceLists.Off => false,
            InheritanceLists.Implementers => item.Type == MemberType.Interface,
            _ => true,
        };
        if (!keep)
        {
            item.DerivedClasses = null;
        }
    }

    private void OverrideRepository(Docfx.DataContracts.Common.SourceDetail? source)
    {
        if (source?.Remote is not { } remote)
        {
            return;
        }

        if (manifest.RepositoryUrl.Length > 0)
        {
            remote.Repo = manifest.RepositoryUrl;
        }

        if (manifest.RepositoryBranch.Length > 0)
        {
            remote.Branch = manifest.RepositoryBranch;
        }
    }

    /// <summary>API pages start with the YamlMime header; toc.yml doesn't.</summary>
    private static bool IsManagedReference(string path)
    {
        using var reader = new StreamReader(path);
        return reader.ReadLine()?.Contains(k_YamlMime, StringComparison.Ordinal) == true;
    }
}
