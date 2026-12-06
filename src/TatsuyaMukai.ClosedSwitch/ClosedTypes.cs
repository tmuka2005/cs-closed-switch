using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace TatsuyaMukai.ClosedSwitch;

static class ClosedTypes
{
    const string AttributeName = "TatsuyaMukai.ClosedSwitch.ClosedAttribute";

    public static bool IsClosed(ITypeSymbol? type) =>
        type is INamedTypeSymbol named &&
        named.OriginalDefinition.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == AttributeName);

    public static IEnumerable<INamedTypeSymbol> Cases(INamedTypeSymbol closed)
    {
        var def = closed.OriginalDefinition;
        return Nested(def).Where(t => SymbolEqualityComparer.Default.Equals(t.BaseType?.OriginalDefinition, def));
    }

    static IEnumerable<INamedTypeSymbol> Nested(INamedTypeSymbol type)
    {
        foreach (var member in type.GetTypeMembers())
        {
            yield return member;
            foreach (var inner in Nested(member))
                yield return inner;
        }
    }

    public static bool IsNestedIn(INamedTypeSymbol type, INamedTypeSymbol container)
    {
        for (var t = type.ContainingType; t != null; t = t.ContainingType)
            if (SymbolEqualityComparer.Default.Equals(t.OriginalDefinition, container.OriginalDefinition))
                return true;
        return false;
    }

    public static List<string> Missing(ITypeSymbol input, IEnumerable<ISwitchExpressionArmOperation> arms)
    {
        var coverage = new Coverage(input);
        foreach (var arm in arms)
            if (arm.Guard == null)
                coverage.Add(arm.Pattern);

        if (coverage.All)
            return new List<string>();

        var named = (INamedTypeSymbol)input;
        if (named.TypeKind == TypeKind.Enum)
        {
            return named.GetMembers().OfType<IFieldSymbol>()
                .Where(f => f.HasConstantValue && !coverage.Values.Contains(f.ConstantValue))
                .Select(f => f.Name)
                .ToList();
        }

        var missing = new List<string>();
        CollectMissing(named, coverage, missing);
        return missing;
    }

    static void CollectMissing(INamedTypeSymbol closed, Coverage coverage, List<string> missing)
    {
        foreach (var c in Cases(closed))
        {
            if (coverage.Covers(c))
                continue;
            if (IsClosed(c) && c.IsAbstract)
                CollectMissing(c, coverage, missing);
            else
                missing.Add(c.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
        }
    }

    sealed class Coverage
    {
        readonly ITypeSymbol input;
        readonly HashSet<ITypeSymbol> types = new(SymbolEqualityComparer.Default);
        public readonly HashSet<object?> Values = new();
        public bool All { get; private set; }

        public Coverage(ITypeSymbol input) => this.input = input;

        public bool Covers(INamedTypeSymbol type)
        {
            for (ITypeSymbol? t = type.OriginalDefinition; t != null; t = t.BaseType?.OriginalDefinition)
                if (types.Contains(t))
                    return true;
            return false;
        }

        public void Add(IPatternOperation pattern)
        {
            switch (pattern)
            {
                case IDiscardPatternOperation:
                    All = true;
                    break;
                case IDeclarationPatternOperation p:
                    AddType(p.MatchesNull ? input : p.MatchedType);
                    break;
                case ITypePatternOperation p:
                    AddType(p.MatchedType);
                    break;
                case IRecursivePatternOperation p when p.DeconstructionSubpatterns.All(IsIrrefutable) &&
                                                       p.PropertySubpatterns.All(s => IsIrrefutable(s.Pattern)):
                    AddType(p.MatchedType);
                    break;
                case IBinaryPatternOperation { OperatorKind: BinaryOperatorKind.Or } p:
                    Add(p.LeftPattern);
                    Add(p.RightPattern);
                    break;
                case IConstantPatternOperation p when p.Value.ConstantValue.HasValue:
                    Values.Add(p.Value.ConstantValue.Value);
                    break;
            }
        }

        void AddType(ITypeSymbol? type)
        {
            if (type == null)
                return;
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, input.OriginalDefinition))
                All = true;
            else
                types.Add(type.OriginalDefinition);
        }

        static bool IsIrrefutable(IPatternOperation pattern) =>
            pattern is IDiscardPatternOperation or IDeclarationPatternOperation { MatchesNull: true };
    }
}
