using System;
using System.Collections.Generic;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>The lowest visibility documented without a rule, from most to least restrictive.</summary>
    internal enum ApiScope
    {
        [Tooltip("Public types and members only.")]
        Public,

        [Tooltip("Also protected and protected internal members: what other assemblies can reach by inheriting.")]
        Protected,

        [Tooltip("Also internal and private protected: everything the assembly itself can use.")]
        Internal,

        [Tooltip("Everything, private members included.")]
        Private,
    }

    internal enum RuleAction
    {
        Include,
        Exclude,
    }

    internal enum RuleMatch
    {
        Attribute,
        Namespace,

        [InspectorName("Name Pattern")]
        NamePattern,

        [InspectorName("Source Path")]
        SourcePath,
    }

    internal enum RuleTarget
    {
        Both,
        Types,
        Members,
    }

    /// <summary>
    /// One include or exclude rule. The API scope is a single threshold; rules cover what it can't, such as
    /// private fields the Inspector shows, or generated code. Exclusion always wins, so a rule can't bring
    /// back what another one removes. The tool applies them (EasyDocFX.Tool.ApiFilter).
    /// </summary>
    [Serializable]
    internal sealed class ApiRule
    {
        [SerializeField]
        private bool m_Enabled = true;

        [SerializeField]
        private RuleAction m_Action;

        [SerializeField]
        private RuleMatch m_MatchBy;

        [SerializeField]
        private string m_Value = "";

        [SerializeField]
        private RuleTarget m_AppliesTo;

        public bool Enabled => m_Enabled;

        public RuleAction Action => m_Action;

        public RuleMatch MatchBy => m_MatchBy;

        public string Value => m_Value;

        public RuleTarget AppliesTo => m_AppliesTo;

        public static ApiRule Create(RuleAction action, RuleMatch matchBy, string value, RuleTarget appliesTo)
        {
            return new ApiRule { m_Action = action, m_MatchBy = matchBy, m_Value = value, m_AppliesTo = appliesTo };
        }

        /// <summary>The rules a new project starts with; each can be switched off or deleted.</summary>
        public static List<ApiRule> CreateDefaults()
        {
            return new List<ApiRule>
            {
                // Private fields the Inspector shows are part of how a component is used.
                Create(RuleAction.Include, RuleMatch.Attribute, "UnityEngine.SerializeField", RuleTarget.Members),
                Create(RuleAction.Include, RuleMatch.Attribute, "UnityEngine.SerializeReference", RuleTarget.Members),
                Create(RuleAction.Exclude, RuleMatch.Attribute, "System.CodeDom.Compiler.GeneratedCode", RuleTarget.Both),
                Create(RuleAction.Exclude, RuleMatch.Attribute, "System.Runtime.CompilerServices.CompilerGenerated", RuleTarget.Both),
                // Source generator output that carries no attribute.
                Create(RuleAction.Exclude, RuleMatch.SourcePath, "*.g.cs", RuleTarget.Both),
                Create(RuleAction.Exclude, RuleMatch.Attribute, "System.ComponentModel.EditorBrowsable(Never)", RuleTarget.Both),
            };
        }

        /// <summary>What the value means for a match kind, for the value field's tooltip.</summary>
        public static string DescribeValue(RuleMatch matchBy)
        {
            switch (matchBy)
            {
                case RuleMatch.Attribute:
                    return "An attribute, short or full name, without the Attribute suffix if you like. Attributes derived from it match too. "
                        + "Add constructor arguments to match only those, e.g. EditorBrowsable(Never).";
                case RuleMatch.Namespace:
                    return "A namespace; the namespaces inside it match too. * matches any text, e.g. MyGame.*.Tests.";
                case RuleMatch.NamePattern:
                    return "A type or member name, or a full name such as MyGame.Player.Jump. * matches any text, ? one character, e.g. *Test*.";
                default:
                    return "Files relative to the project folder, e.g. Assets/Scripts/Debug/**. * stays within a folder and ** crosses folders. "
                        + "A pattern without / matches file names in any folder, e.g. *.g.cs. A symbol matches when all its files do.";
            }
        }
    }
}
