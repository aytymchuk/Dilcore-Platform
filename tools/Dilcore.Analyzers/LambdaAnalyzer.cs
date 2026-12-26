namespace Dilcore.Analyzers;

internal static class LambdaAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.LambdaBody,
        "Lambda bodies must be simple conditions or object initializers",
        "Lambda body must be a simple condition or object initializer; move other logic to a separate method",
        "Maintainability",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static void Register(AnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.ParenthesizedLambdaExpression,
            SyntaxKind.SimpleLambdaExpression,
            SyntaxKind.AnonymousMethodExpression);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var lambda = (AnonymousFunctionExpressionSyntax)context.Node;
        if (IsExpressionTree(context, lambda) || IsAllowedBody(context, lambda))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, lambda.Body.GetLocation()));
    }

    private static bool IsExpressionTree(SyntaxNodeAnalysisContext context, AnonymousFunctionExpressionSyntax lambda)
    {
        var converted = context.SemanticModel.GetTypeInfo(lambda, context.CancellationToken).ConvertedType;
        return converted is INamedTypeSymbol named
            && named.OriginalDefinition.ToDisplayString() == "System.Linq.Expressions.Expression<TDelegate>";
    }

    private static bool IsAllowedBody(SyntaxNodeAnalysisContext context, AnonymousFunctionExpressionSyntax lambda)
    {
        if (lambda.Body is BlockSyntax block)
        {
            return IsAllowedBlock(context, lambda, block);
        }

        return lambda.Body is ExpressionSyntax expression && IsAllowedExpression(context, lambda, expression);
    }

    private static bool IsAllowedBlock(
        SyntaxNodeAnalysisContext context,
        AnonymousFunctionExpressionSyntax lambda,
        BlockSyntax block)
    {
        if (block.Statements.Count == 0)
        {
            return true;
        }

        if (block.Statements.Count != 1)
        {
            return false;
        }

        return block.Statements[0] switch
        {
            ReturnStatementSyntax { Expression: { } expression } => IsAllowedExpression(context, lambda, expression),
            ExpressionStatementSyntax expressionStatement => IsAllowedExpression(context, lambda, expressionStatement.Expression),
            _ => false
        };
    }

    private static bool IsAllowedExpression(
        SyntaxNodeAnalysisContext context,
        AnonymousFunctionExpressionSyntax lambda,
        ExpressionSyntax expression)
    {
        if (IsInitializer(expression))
        {
            return true;
        }

        return ReturnsBool(context, lambda) && IsSimpleCondition(expression);
    }

    private static bool ReturnsBool(SyntaxNodeAnalysisContext context, AnonymousFunctionExpressionSyntax lambda)
    {
        var converted = context.SemanticModel.GetTypeInfo(lambda, context.CancellationToken).ConvertedType;
        if (converted is not INamedTypeSymbol named)
        {
            return false;
        }

        var invoke = named.DelegateInvokeMethod;
        return invoke?.ReturnType.SpecialType == SpecialType.System_Boolean;
    }

    private static bool IsInitializer(ExpressionSyntax expression)
    {
        return expression switch
        {
            ObjectCreationExpressionSyntax { Initializer: not null } => true,
            ImplicitObjectCreationExpressionSyntax { Initializer: not null } => true,
            AnonymousObjectCreationExpressionSyntax => true,
            WithExpressionSyntax => true,
            ArrayCreationExpressionSyntax { Initializer: not null } => true,
            ImplicitArrayCreationExpressionSyntax => true,
            CollectionExpressionSyntax => true,
            ParenthesizedExpressionSyntax parenthesized => IsInitializer(parenthesized.Expression),
            _ => false
        };
    }

    private static bool IsSimpleCondition(ExpressionSyntax expression)
    {
        return expression switch
        {
            LiteralExpressionSyntax literal => IsConditionLiteral(literal),
            IdentifierNameSyntax => true,
            PredefinedTypeSyntax => true,
            TypeOfExpressionSyntax => true,
            MemberAccessExpressionSyntax member => IsSimpleCondition(member.Expression),
            ElementAccessExpressionSyntax element => IsSimpleCondition(element.Expression),
            ConditionalAccessExpressionSyntax conditional => IsSimpleCondition(conditional.Expression),
            ParenthesizedExpressionSyntax parenthesized => IsSimpleCondition(parenthesized.Expression),
            PrefixUnaryExpressionSyntax unary => unary.IsKind(SyntaxKind.LogicalNotExpression)
                && IsSimpleCondition(unary.Operand),
            BinaryExpressionSyntax binary => IsConditionOperator(binary) && IsSimpleCondition(binary.Left)
                && IsSimpleCondition(binary.Right),
            IsPatternExpressionSyntax isPattern => IsSimpleCondition(isPattern.Expression)
                && IsSimplePattern(isPattern.Pattern),
            InvocationExpressionSyntax invocation => IsSimpleConditionInvocation(invocation),
            _ => false
        };
    }

    private static bool IsConditionLiteral(LiteralExpressionSyntax literal)
    {
        return literal.IsKind(SyntaxKind.TrueLiteralExpression)
            || literal.IsKind(SyntaxKind.FalseLiteralExpression)
            || literal.IsKind(SyntaxKind.NullLiteralExpression)
            || literal.IsKind(SyntaxKind.NumericLiteralExpression)
            || literal.IsKind(SyntaxKind.StringLiteralExpression);
    }

    private static bool IsConditionOperator(BinaryExpressionSyntax binary)
    {
        return binary.IsKind(SyntaxKind.EqualsExpression)
            || binary.IsKind(SyntaxKind.NotEqualsExpression)
            || binary.IsKind(SyntaxKind.LessThanExpression)
            || binary.IsKind(SyntaxKind.LessThanOrEqualExpression)
            || binary.IsKind(SyntaxKind.GreaterThanExpression)
            || binary.IsKind(SyntaxKind.GreaterThanOrEqualExpression)
            || binary.IsKind(SyntaxKind.LogicalAndExpression)
            || binary.IsKind(SyntaxKind.LogicalOrExpression)
            || binary.IsKind(SyntaxKind.CoalesceExpression);
    }

    private static bool IsSimpleConditionInvocation(InvocationExpressionSyntax invocation)
    {
        if (invocation.Expression is MemberAccessExpressionSyntax member && !IsSimpleCondition(member.Expression))
        {
            return false;
        }

        foreach (var argument in invocation.ArgumentList.Arguments)
        {
            if (!IsSimpleCondition(argument.Expression) && !IsSimpleConditionArgument(argument.Expression))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSimpleConditionArgument(ExpressionSyntax expression)
    {
        return expression is MemberAccessExpressionSyntax or IdentifierNameSyntax or LiteralExpressionSyntax
            || expression is InvocationExpressionSyntax invocation && IsSimpleConditionInvocation(invocation);
    }

    private static bool IsSimplePattern(PatternSyntax pattern)
    {
        return pattern switch
        {
            ConstantPatternSyntax constant => IsSimpleCondition(constant.Expression),
            DeclarationPatternSyntax => true,
            TypePatternSyntax => true,
            VarPatternSyntax => true,
            DiscardPatternSyntax => true,
            RecursivePatternSyntax recursive => IsSimpleRecursivePattern(recursive),
            RelationalPatternSyntax relational => IsSimpleCondition(relational.Expression),
            UnaryPatternSyntax unary => IsSimplePattern(unary.Pattern),
            BinaryPatternSyntax binary => IsSimplePattern(binary.Left) && IsSimplePattern(binary.Right),
            ParenthesizedPatternSyntax parenthesized => IsSimplePattern(parenthesized.Pattern),
            ListPatternSyntax list => IsSimpleListPattern(list),
            _ => false
        };
    }

    private static bool IsSimpleRecursivePattern(RecursivePatternSyntax recursive)
    {
        if (recursive.PositionalPatternClause is not null)
        {
            return false;
        }

        if (recursive.PropertyPatternClause is null)
        {
            return true;
        }

        foreach (var subpattern in recursive.PropertyPatternClause.Subpatterns)
        {
            if (!IsSimplePattern(subpattern.Pattern))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSimpleListPattern(ListPatternSyntax list)
    {
        foreach (var pattern in list.Patterns)
        {
            if (pattern is SlicePatternSyntax)
            {
                continue;
            }

            if (!IsSimplePattern(pattern))
            {
                return false;
            }
        }

        return true;
    }
}
