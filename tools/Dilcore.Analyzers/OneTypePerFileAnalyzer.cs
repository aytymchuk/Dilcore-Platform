using System.Linq;

namespace Dilcore.Analyzers;

internal static class OneTypePerFileAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.OneTypePerFile,
        "A file must declare only one type",
        "File declares {0} types; only one class, record, struct, interface, or enum is allowed",
        "Maintainability",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static void Register(AnalysisContext context)
    {
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private static void Analyze(SyntaxTreeAnalysisContext context)
    {
        var root = context.Tree.GetRoot(context.CancellationToken);
        var types = root.DescendantNodes().Where(IsTypeDeclaration).ToList();
        if (types.Count <= 1)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, types[1].GetLocation(), types.Count));
    }

    private static bool IsTypeDeclaration(SyntaxNode node)
    {
        return node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax;
    }
}
