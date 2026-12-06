using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TatsuyaMukai.ClosedSwitch;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClosedSwitchSuppressor : DiagnosticSuppressor
{
    static readonly SuppressionDescriptor NotExhaustive = new(
        "CLSWS8509", "CS8509", "Switch expressions on closed types are checked by CLSW001");

    static readonly SuppressionDescriptor UnnamedEnumValue = new(
        "CLSWS8524", "CS8524", "Switch expressions on closed enums are checked by CLSW001");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions { get; } =
        ImmutableArray.Create(NotExhaustive, UnnamedEnumValue);

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            var tree = diagnostic.Location.SourceTree;
            if (tree == null)
                continue;

            var node = tree.GetRoot(context.CancellationToken).FindNode(diagnostic.Location.SourceSpan);
            var sw = node.FirstAncestorOrSelf<SwitchExpressionSyntax>();
            if (sw == null)
                continue;

            var type = context.GetSemanticModel(tree).GetTypeInfo(sw.GoverningExpression, context.CancellationToken).Type;
            if (!ClosedTypes.IsClosed(type))
                continue;

            var descriptor = diagnostic.Id == NotExhaustive.SuppressedDiagnosticId ? NotExhaustive : UnnamedEnumValue;
            context.ReportSuppression(Suppression.Create(descriptor, diagnostic));
        }
    }
}
