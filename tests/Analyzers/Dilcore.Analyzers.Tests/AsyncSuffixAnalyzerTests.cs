namespace Dilcore.Analyzers.Tests;

public class AsyncSuffixAnalyzerTests
{
    [Test]
    public void Analyze_WhenTaskMethodLacksAsyncSuffix_ReportsDilcore001()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TaskWithoutAsync);

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.AsyncSuffix);
    }

    [Test]
    public void Analyze_WhenTaskMethodHasAsyncSuffix_DoesNotReportDilcore001()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TaskWithAsync);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.AsyncSuffix);
    }

    [Test]
    public void Analyze_WhenMediatRHandleReturnsTask_DoesNotReportDilcore001()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.MediatRHandle);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.AsyncSuffix);
    }
}
