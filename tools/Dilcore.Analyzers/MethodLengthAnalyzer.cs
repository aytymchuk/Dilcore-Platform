using Microsoft.CodeAnalysis.Text;

namespace Dilcore.Analyzers;

internal static class MethodLengthAnalyzer
{
    private const int MaxLines = 20;

    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.MethodLength,
        "Methods must not exceed 20 lines",
        "Method '{0}' has {1} lines and exceeds the maximum of 20",
        "Maintainability",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static void Register(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.LocalFunctionStatement);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var span = GetCountedSpan(context.Node).GetLineSpan();
        var lines = span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
        if (lines <= MaxLines)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, context.Node.GetLocation(), GetName(context.Node), lines));
    }

    private static string GetName(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
            LocalFunctionStatementSyntax local => local.Identifier.ValueText,
            _ => node.Kind().ToString()
        };
    }

    private static Location GetCountedSpan(SyntaxNode node)
    {
        var start = node switch
        {
            MethodDeclarationSyntax method => method.ReturnType.SpanStart,
            ConstructorDeclarationSyntax constructor => constructor.Identifier.SpanStart,
            LocalFunctionStatementSyntax local => local.ReturnType.SpanStart,
            _ => node.SpanStart
        };

        return Location.Create(node.SyntaxTree, TextSpan.FromBounds(start, node.Span.End));
    }
}
