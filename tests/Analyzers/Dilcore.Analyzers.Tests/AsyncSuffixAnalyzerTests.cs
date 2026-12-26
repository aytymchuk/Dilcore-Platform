namespace Dilcore.Analyzers.Tests;

public class AsyncSuffixAnalyzerTests
{
    [Test]
    public void Analyze_WhenTaskMethodLacksAsyncSuffix_ReportsDilcore001()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TaskWithoutAsync);

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.AsyncSuffix);
    }

    [Test]
    public void Analyze_WhenTaskMethodHasAsyncSuffix_DoesNotReportDilcore001()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TaskWithAsync);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.AsyncSuffix);
    }

    [Test]
    public void Analyze_WhenMediatRHandleReturnsTask_DoesNotReportDilcore001()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.MediatRHandle);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.AsyncSuffix);
    }
}