namespace Dilcore.Analyzers.Tests;

public class LambdaAnalyzerTests
{
    [Test]
    public void Analyze_WhenLambdaProjectsValue_ReportsDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaProjection);

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaCallsMappingMethod_ReportsDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMappingCall);

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaHasMultipleStatements_ReportsDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMultiStatement);

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaAssignsValue_ReportsDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaAssignment);

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsSimpleCondition_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaSimpleCondition);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsEqualsCondition_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaEqualsCondition);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsInvocationCondition_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaInvocationCondition);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsCombinedCondition_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaCombinedCondition);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsNullCondition_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaNullCondition);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsObjectInitializer_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaObjectInitializer);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsMultilineObjectInitializer_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMultilineObjectInitializer);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsMultilineWithExpression_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaMultilineWithExpression);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }

    [Test]
    public void Analyze_WhenLambdaIsExpressionTree_DoesNotReportDilcore005()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.LambdaExpressionTree);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.LambdaBody);
    }
}
