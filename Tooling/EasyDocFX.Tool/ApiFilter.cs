using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace EasyDocFX.Tool;

/// <summary>
/// Decides which types and members get documented, from the API scope and the user's rules. DocFX's own filter
/// file can't express what Unity projects need (a private field only when it is serialized, a source path, an
/// attribute and the ones derived from it), so DocFX calls this for every symbol instead.
/// </summary>
/// <remarks>
/// Order: an exclude rule always wins; otherwise a symbol in scope is documented; otherwise an include rule can
/// still bring it in. Members and nested types are documented only when every type around them is.
/// </remarks>
internal sealed class ApiFilter
{
    private readonly ApiScope m_Scope;
    private readonly bool m_ExplicitInterfaceImplementations;
    private readonly string m_ProjectFolder;
    private readonly List<(ApiRule Rule, Func<ISymbol, bool> Matches)> m_Excludes = [];
    private readonly List<(ApiRule Rule, Func<ISymbol, bool> Matches)> m_Includes = [];
    private readonly IReadOnlyList<string> m_HiddenAttributes;

    private int m_Documented;
    private int m_Excluded;
    private int m_Included;

    public ApiFilter(Manifest manifest)
    {
        m_Scope = manifest.ApiScope;
        m_ExplicitInterfaceImplementations = manifest.ExplicitInterfaceImplementations;
        m_ProjectFolder = manifest.ProjectFolder;
        m_HiddenAttributes = manifest.HiddenAttributes;
        foreach (ApiRule rule in manifest.Rules)
        {
            (rule.Action == RuleAction.Exclude ? m_Excludes : m_Includes).Add((rule, CreateMatcher(rule)));
        }
    }

    /// <summary>One line for the log: how the rules changed the result.</summary>
    public string Summary => $"Documented {m_Documented} types and members of the project; {m_Included} brought in by include rules, {m_Excluded} removed by exclude rules.";

    /// <summary>
    /// Whether pages leave the attribute out of syntax blocks and attribute lists. Rules still see every attribute,
    /// so hiding one never changes what gets documented.
    /// </summary>
    public bool IsHiddenAttribute(ISymbol attributeType)
    {
        return attributeType is INamedTypeSymbol type && m_HiddenAttributes.Any(name => IsOrDerivesFrom(type, name.Trim()));
    }

    /// <returns>True to document, false to leave out, null to let DocFX decide (namespaces and compiler-made symbols).</returns>
    public bool? Decide(ISymbol symbol)
    {
        if (symbol is INamespaceSymbol || symbol.IsImplicitlyDeclared)
        {
            return null;
        }

        // DocFX asks about nested types on their own and trusts an Include, so a type's decision has to cover
        // what's inside it.
        if (symbol.ContainingType is { } container && !IsDocumented(container))
        {
            return false;
        }

        // DocFX also asks about referenced code (e.g. MonoBehaviour's members, for inherited member lists). The
        // same decisions apply there, but only the project's own code counts for the summary.
        bool own = symbol.DeclaringSyntaxReferences.Length > 0;
        switch (Classify(symbol))
        {
            case Outcome.Excluded:
                Count(own, ref m_Excluded);
                return false;
            case Outcome.InScope:
                Count(own, ref m_Documented);
                return true;
            case Outcome.Included:
                Count(own, ref m_Included);
                Count(own, ref m_Documented);
                return true;
            default:
                return false;
        }
    }

    /// <summary>What the rules and the scope say about one symbol, apart from the types around it.</summary>
    private enum Outcome
    {
        Excluded,
        InScope,
        Included,
        LeftOut,
    }

    /// <summary>The decision for the type and every type around it, without counting.</summary>
    private bool IsDocumented(INamedTypeSymbol type)
    {
        return Classify(type) is Outcome.InScope or Outcome.Included && (type.ContainingType == null || IsDocumented(type.ContainingType));
    }

    private Outcome Classify(ISymbol symbol)
    {
        if (m_Excludes.Any(exclude => AppliesTo(exclude.Rule, symbol) && exclude.Matches(symbol)))
        {
            return Outcome.Excluded;
        }

        if (IsInScope(symbol))
        {
            return Outcome.InScope;
        }

        return m_Includes.Any(include => AppliesTo(include.Rule, symbol) && include.Matches(symbol)) ? Outcome.Included : Outcome.LeftOut;
    }

    private static void Count(bool own, ref int counter)
    {
        if (own)
        {
            Interlocked.Increment(ref counter);
        }
    }

    private bool IsInScope(ISymbol symbol)
    {
        INamedTypeSymbol? implementedInterface = ExplicitlyImplementedInterface(symbol);
        if (implementedInterface != null)
        {
            // Explicit implementations are private to C#, but belong to the interface's API.
            return m_ExplicitInterfaceImplementations && IsInScope(implementedInterface.DeclaredAccessibility);
        }

        return IsInScope(symbol.DeclaredAccessibility);
    }

    private bool IsInScope(Accessibility accessibility)
    {
        ApiScope needed = accessibility switch
        {
            Accessibility.Public or Accessibility.NotApplicable => ApiScope.Public,
            Accessibility.Protected or Accessibility.ProtectedOrInternal => ApiScope.Protected,
            Accessibility.Internal or Accessibility.ProtectedAndInternal => ApiScope.Internal,
            _ => ApiScope.Private,
        };
        return needed <= m_Scope;
    }

    /// <summary>The interface a member explicitly implements, if it is an explicit implementation.</summary>
    private static INamedTypeSymbol? ExplicitlyImplementedInterface(ISymbol symbol)
    {
        ISymbol? implemented = symbol switch
        {
            IMethodSymbol method => method.ExplicitInterfaceImplementations.FirstOrDefault(),
            IPropertySymbol property => property.ExplicitInterfaceImplementations.FirstOrDefault(),
            IEventSymbol @event => @event.ExplicitInterfaceImplementations.FirstOrDefault(),
            _ => null,
        };
        return implemented?.ContainingType;
    }

    private static bool AppliesTo(ApiRule rule, ISymbol symbol)
    {
        bool isType = symbol is INamedTypeSymbol;
        return rule.AppliesTo == RuleTarget.Both || (rule.AppliesTo == RuleTarget.Types) == isType;
    }

    private Func<ISymbol, bool> CreateMatcher(ApiRule rule)
    {
        string value = rule.Value.Trim();
        switch (rule.MatchBy)
        {
            case RuleMatch.Attribute:
                return CreateAttributeMatcher(value);
            case RuleMatch.Namespace:
            {
                Regex pattern = Glob(value, segmentSeparator: null, RegexOptions.None);
                return symbol => Namespaces(symbol).Any(pattern.IsMatch);
            }
            case RuleMatch.NamePattern:
            {
                Regex pattern = Glob(value, segmentSeparator: null, RegexOptions.None);
                return symbol => pattern.IsMatch(symbol.Name) || pattern.IsMatch(FullName(symbol));
            }
            default:
            {
                // Paths compare without case: the same settings must work on every OS.
                bool wholePath = value.Contains('/');
                Regex pattern = Glob(value.TrimStart('/'), '/', RegexOptions.IgnoreCase);
                return symbol =>
                {
                    var paths = symbol.DeclaringSyntaxReferences.Select(reference => ProjectPath(reference.SyntaxTree.FilePath)).ToList();
                    return paths.Count > 0 && paths.All(path => pattern.IsMatch(wholePath ? path : Path.GetFileName(path)));
                };
            }
        }
    }

    /// <summary>
    /// <c>Name</c> or <c>Name(arg, …)</c>. The name may be short or full, with or without the Attribute suffix,
    /// and matches derived attributes too. Arguments compare in order with the constructor's; an enum argument
    /// by its member name.
    /// </summary>
    private static Func<ISymbol, bool> CreateAttributeMatcher(string value)
    {
        int open = value.IndexOf('(');
        string name = (open < 0 ? value : value[..open]).Trim();
        string[] arguments = open < 0 ? [] : value[(open + 1)..].TrimEnd(')', ' ').Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return symbol => symbol.GetAttributes().Any(attribute =>
            IsOrDerivesFrom(attribute.AttributeClass, name) && ArgumentsMatch(attribute.ConstructorArguments, arguments));
    }

    private static bool IsOrDerivesFrom(INamedTypeSymbol? type, string name)
    {
        for (; type != null; type = type.BaseType)
        {
            string fullName = type.ToDisplayString();
            if (NameMatches(type.Name, name) || NameMatches(fullName, name))
            {
                return true;
            }
        }

        return false;
    }

    private static bool NameMatches(string typeName, string name)
    {
        return typeName == name || typeName == name + "Attribute";
    }

    private static bool ArgumentsMatch(IReadOnlyList<TypedConstant> actual, string[] expected)
    {
        if (expected.Length > actual.Count)
        {
            return false;
        }

        for (int i = 0; i < expected.Length; i++)
        {
            // "EditorBrowsableState.Never" and "Never" both name the enum member.
            string wanted = expected[i].Trim('"');
            wanted = actual[i].Type?.TypeKind == TypeKind.Enum ? wanted[(wanted.LastIndexOf('.') + 1)..] : wanted;
            if (!string.Equals(ArgumentText(actual[i]), wanted, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static string ArgumentText(TypedConstant argument)
    {
        if (argument.Kind == TypedConstantKind.Enum && argument.Type is INamedTypeSymbol enumType)
        {
            IFieldSymbol? member = enumType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(field => field.HasConstantValue && Equals(field.ConstantValue, argument.Value));
            if (member != null)
            {
                return member.Name;
            }
        }

        return argument.Value switch
        {
            null => "null",
            bool flag => flag ? "true" : "false",
            ITypeSymbol type => type.Name,
            _ => Convert.ToString(argument.Value, CultureInfo.InvariantCulture) ?? "",
        };
    }

    /// <summary>The symbol's namespace and every namespace around it, so a rule on a namespace covers those inside.</summary>
    private static IEnumerable<string> Namespaces(ISymbol symbol)
    {
        for (INamespaceSymbol? space = symbol.ContainingNamespace; space is { IsGlobalNamespace: false }; space = space.ContainingNamespace)
        {
            yield return space.ToDisplayString();
        }
    }

    /// <summary><c>Namespace.Type.Nested.Member</c>, without generic arguments or parameters.</summary>
    private static string FullName(ISymbol symbol)
    {
        if (symbol.ContainingType != null)
        {
            return FullName(symbol.ContainingType) + "." + symbol.Name;
        }

        return symbol.ContainingNamespace is { IsGlobalNamespace: false } space ? space.ToDisplayString() + "." + symbol.Name : symbol.Name;
    }

    private string ProjectPath(string path)
    {
        string relative = Path.IsPathRooted(path) ? Path.GetRelativePath(m_ProjectFolder, path) : path;
        return relative.Replace('\\', '/');
    }

    /// <param name="segmentSeparator">
    /// Null: <c>*</c> matches anything. Otherwise <c>*</c> stops at the separator and <c>**</c> crosses it.
    /// </param>
    private static Regex Glob(string pattern, char? segmentSeparator, RegexOptions options)
    {
        string anyInSegment = segmentSeparator == null ? ".*" : $"[^{Regex.Escape(segmentSeparator.ToString()!)}]*";
        string regex = Regex.Escape(pattern)
            .Replace(@"\*\*/", "(?:.*/)?")
            .Replace(@"\*\*", ".*")
            .Replace(@"\*", anyInSegment)
            .Replace(@"\?", ".");
        return new Regex($"^{regex}$", options | RegexOptions.CultureInvariant);
    }
}
