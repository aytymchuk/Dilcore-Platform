using System.Collections.Immutable;
using System.Linq;
using Dilcore.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dilcore.Analyzers.Tests;

internal static class AnalyzerTestHost
{
    public static Diagnostic[] GetDiagnostics(string source)
    {
        var compiled = CreateCompilation(source).WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new DilcoreAnalyzer()));
        return compiled.GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult().ToArray();
    }

    private static CSharpCompilation CreateCompilation(string source)
    {
        return CSharpCompilation.Create(
            "AnalyzerTests",
            [CSharpSyntaxTree.ParseText(source)],
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static MetadataReference[] GetReferences()
    {
        var paths = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        return paths.Select(CreateReference).ToArray();
    }

    private static MetadataReference CreateReference(string path)
    {
        return MetadataReference.CreateFromFile(path);
    }
}
