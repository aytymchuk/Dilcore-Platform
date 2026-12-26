using System.Collections.Immutable;

namespace Dilcore.Analyzers;

internal static class AsyncSuffixAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.AsyncSuffix,
        "Task-returning methods must end with Async",
        "Method '{0}' returns Task or ValueTask and must end with Async",
        "Naming",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly ImmutableHashSet<string> AllowedNames = ImmutableHashSet.Create(
        "Handle",
        "Invoke",
        "ReceiveReminder");

    public static void Register(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.MethodDeclaration);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(method, context.CancellationToken);
        if (symbol is null || !ReturnsTask(symbol.ReturnType))
        {
            return;
        }

        var name = method.Identifier.ValueText;
        if (name.EndsWith("Async", StringComparison.Ordinal) || AllowedNames.Contains(name) || IsNunitTestName(name))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, method.Identifier.GetLocation(), name));
    }

    private static bool ReturnsTask(ITypeSymbol returnType)
    {
        var name = returnType.OriginalDefinition.ToDisplayString();
        return name is "System.Threading.Tasks.Task"
            or "System.Threading.Tasks.Task<TResult>"
            or "System.Threading.Tasks.ValueTask"
            or "System.Threading.Tasks.ValueTask<TResult>";
    }

    private static bool IsNunitTestName(string name)
    {
        return name.Contains("_");
    }
}
