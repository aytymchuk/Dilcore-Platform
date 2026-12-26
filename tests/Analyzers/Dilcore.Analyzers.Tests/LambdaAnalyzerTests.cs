namespace Dilcore.Analyzers.Tests;

public class LambdaAnalyzerTests
{
    [Test]
    public void Analyze_WhenLambdaProjectsValue_ReportsDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaProjection);

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaCallsMappingMethod_ReportsDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMappingCall);

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaHasMultipleStatements_ReportsDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMultiStatement);

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaAssignsValue_ReportsDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaAssignment);

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsSimpleCondition_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaSimpleCondition);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsEqualsCondition_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaEqualsCondition);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsInvocationCondition_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaInvocationCondition);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsCombinedCondition_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaCombinedCondition);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsNullCondition_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaNullCondition);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsObjectInitializer_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaObjectInitializer);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsMultilineObjectInitializer_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMultilineObjectInitializer);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsMultilineWithExpression_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMultilineWithExpression);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsExpressionTree_DoesNotReportDilcore005()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaExpressionTree);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }
}