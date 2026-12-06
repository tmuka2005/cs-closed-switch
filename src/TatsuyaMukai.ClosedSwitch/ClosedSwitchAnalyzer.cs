using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace TatsuyaMukai.ClosedSwitch;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClosedSwitchAnalyzer : DiagnosticAnalyzer
{
    const string Category = "ClosedSwitch";

    public static readonly DiagnosticDescriptor NotExhaustive = new(
        "CLSW001", "Switch expression is not exhaustive",
        "Switch expression on '{0}' does not handle: {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NotAbstract = new(
        "CLSW002", "Closed class must be abstract",
        "Closed class '{0}' must be abstract",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NonPrivateConstructor = new(
        "CLSW003", "Closed class constructors must be private",
        "Constructor of closed class '{0}' must be private",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ExternalCase = new(
        "CLSW004", "Case of closed class must be nested in it",
        "'{0}' derives from closed class '{1}' but is not nested in it",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(NotExhaustive, NotAbstract, NonPrivateConstructor, ExternalCase);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeSwitch, OperationKind.SwitchExpression);
        context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
    }

    static void AnalyzeSwitch(OperationAnalysisContext context)
    {
        var sw = (ISwitchExpressionOperation)context.Operation;
        var input = sw.Value.Type;
        if (!ClosedTypes.IsClosed(input))
            return;

        var missing = ClosedTypes.Missing(input!, sw.Arms);
        if (missing.Count == 0)
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            NotExhaustive, sw.Syntax.GetLocation(),
            input!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            string.Join(", ", missing)));
    }

    static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;

        if (type.TypeKind == TypeKind.Class && ClosedTypes.IsClosed(type))
        {
            if (!type.IsAbstract)
                Report(context, NotAbstract, type, type.Name);

            foreach (var ctor in type.InstanceConstructors)
            {
                if (ctor.DeclaredAccessibility == Accessibility.Private || IsRecordCopyConstructor(type, ctor))
                    continue;
                Report(context, NonPrivateConstructor, ctor.IsImplicitlyDeclared ? type : ctor, type.Name);
            }
        }

        var baseType = type.BaseType;
        if (baseType != null && ClosedTypes.IsClosed(baseType) && !ClosedTypes.IsNestedIn(type, baseType))
            Report(context, ExternalCase, type, type.Name, baseType.Name);
    }

    static bool IsRecordCopyConstructor(INamedTypeSymbol type, IMethodSymbol ctor) =>
        type.IsRecord &&
        ctor.Parameters.Length == 1 &&
        SymbolEqualityComparer.Default.Equals(ctor.Parameters[0].Type, type);

    static void Report(SymbolAnalysisContext context, DiagnosticDescriptor descriptor, ISymbol symbol, params object[] args)
    {
        var location = symbol.Locations.FirstOrDefault(l => l.IsInSource) ?? Location.None;
        context.ReportDiagnostic(Diagnostic.Create(descriptor, location, args));
    }
}
