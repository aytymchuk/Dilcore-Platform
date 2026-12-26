namespace Dilcore.Analyzers;

internal static class NestingAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.Nesting,
        "Nested control-flow blocks must not exceed depth 1",
        "Nested block depth {0} exceeds the maximum of 1",
        "Maintainability",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static void Register(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.GetAccessorDeclaration,
            SyntaxKind.SetAccessorDeclaration,
            SyntaxKind.AddAccessorDeclaration,
            SyntaxKind.RemoveAccessorDeclaration,
            SyntaxKind.ParenthesizedLambdaExpression,
            SyntaxKind.SimpleLambdaExpression,
            SyntaxKind.AnonymousMethodExpression);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var body = GetBody(context.Node);
        if (body is null)
        {
            return;
        }

        Walk(context, body, 0);
    }

    private static SyntaxNode? GetBody(SyntaxNode node)
    {
        return node switch
        {
            BaseMethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody,
            LocalFunctionStatementSyntax local => (SyntaxNode?)local.Body ?? local.ExpressionBody,
            AccessorDeclarationSyntax accessor => (SyntaxNode?)accessor.Body ?? accessor.ExpressionBody,
            AnonymousFunctionExpressionSyntax anonymous => anonymous.Body,
            _ => null
        };
    }

    private static void Walk(SyntaxNodeAnalysisContext context, SyntaxNode node, int depth)
    {
        foreach (var child in node.ChildNodes())
        {
            if (child is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
            {
                continue;
            }

            var nextDepth = depth;
            if (IsControlBlock(child))
            {
                nextDepth = IsSiblingClause(child) ? depth : depth + 1;
                if (nextDepth > 1)
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, child.GetLocation(), nextDepth));
                }
            }

            Walk(context, child, nextDepth);
        }
    }

    private static bool IsControlBlock(SyntaxNode node)
    {
        return node is IfStatementSyntax
            or ElseClauseSyntax
            or ForStatementSyntax
            or ForEachStatementSyntax
            or WhileStatementSyntax
            or DoStatementSyntax
            or SwitchStatementSyntax
            or TryStatementSyntax
            or CatchClauseSyntax
            or FinallyClauseSyntax
            or UsingStatementSyntax
            or LockStatementSyntax;
    }

    private static bool IsSiblingClause(SyntaxNode node)
    {
        return node is ElseClauseSyntax or CatchClauseSyntax or FinallyClauseSyntax;
    }
}
