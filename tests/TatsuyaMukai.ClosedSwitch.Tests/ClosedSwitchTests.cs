using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TatsuyaMukai.ClosedSwitch.Tests;

public class ClosedSwitchTests
{
    [Fact]
    public async Task ExhaustiveSwitchesHaveNoDiagnostics()
    {
        var diagnostics = await Analyze("Good.cs");

        Assert.Equal(
            new[] { "CS8524 Good.cs:61" },
            Format(diagnostics.Where(d => !d.IsSuppressed && d.Severity >= DiagnosticSeverity.Warning)));

        Assert.Equal(
            new[] { "CS8509 Good.cs:34", "CS8509 Good.cs:41", "CS8509 Good.cs:49", "CS8524 Good.cs:55" },
            Format(diagnostics.Where(d => d.IsSuppressed)));
    }

    [Fact]
    public async Task ViolationsAreReported()
    {
        var diagnostics = await Analyze("Good.cs", "Bad.cs");

        Assert.Equal(
            new[]
            {
                "CLSW001 Bad.cs:11 Switch expression on 'Shape' does not handle: Hex",
                "CLSW001 Bad.cs:18 Switch expression on 'Shape' does not handle: Circle",
                "CLSW001 Bad.cs:25 Switch expression on 'Expr' does not handle: Num",
                "CLSW001 Bad.cs:31 Switch expression on 'State' does not handle: Run",
                "CLSW001 Bad.cs:5 Switch expression on 'Shape' does not handle: Rect",
                "CLSW002 Bad.cs:41 Closed class 'NotAbstract' must be abstract",
                "CLSW003 Bad.cs:41 Constructor of closed class 'NotAbstract' must be private",
                "CLSW003 Bad.cs:46 Constructor of closed class 'PublicCtor' must be private",
                "CLSW003 Bad.cs:50 Constructor of closed class 'ImplicitCtor' must be private",
                "CLSW004 Bad.cs:38 'Outsider' derives from closed class 'Expr' but is not nested in it",
            },
            Format(diagnostics.Where(d => d.Id.StartsWith("CLSW")), withMessage: true));

        Assert.DoesNotContain(diagnostics, d => !d.IsSuppressed && d.Id == "CS8509");
    }

    static string[] Format(IEnumerable<Diagnostic> diagnostics, bool withMessage = false) =>
        diagnostics
            .Select(d =>
            {
                var span = d.Location.GetLineSpan();
                var text = $"{d.Id} {span.Path}:{span.StartLinePosition.Line + 1}";
                return withMessage ? $"{text} {d.GetMessage()}" : text;
            })
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();

    static async Task<ImmutableArray<Diagnostic>> Analyze(params string[] files)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp9);
        var trees = files.Select(f => CSharpSyntaxTree.ParseText(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Cases", f)), parseOptions, f));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create(
            "Cases", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        CSharpGeneratorDriver
            .Create(new[] { new ClosedAttributeGenerator().AsSourceGenerator() }, parseOptions: parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var generated, out _);

        var analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(new ClosedSwitchAnalyzer(), new ClosedSwitchSuppressor());
        var options = new CompilationWithAnalyzersOptions(
            new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty),
            onAnalyzerException: null,
            concurrentAnalysis: false,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: true);
        return await generated.WithAnalyzers(analyzers, options).GetAllDiagnosticsAsync();
    }
}
