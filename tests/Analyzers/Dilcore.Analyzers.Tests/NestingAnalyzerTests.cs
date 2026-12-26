namespace Dilcore.Analyzers.Tests;

public class NestingAnalyzerTests
{
    [Test]
    public void Analyze_WhenIfContainsNestedIf_ReportsDilcore002()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.NestedIf);

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.Nesting);
    }

    [Test]
    public void Analyze_WhenMethodHasSingleIf_DoesNotReportDilcore002()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.SingleIf);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.Nesting);
    }

    [Test]
    public void Analyze_WhenIfHasElseBranch_DoesNotReportDilcore002()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.IfElse);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.Nesting);
    }

    [Test]
    public void Analyze_WhenTryHasCatch_DoesNotReportDilcore002()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TryCatch);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.Nesting);
    }
}
