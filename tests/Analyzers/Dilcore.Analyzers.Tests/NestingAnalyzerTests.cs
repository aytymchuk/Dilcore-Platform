namespace Dilcore.Analyzers.Tests;

public class NestingAnalyzerTests
{
    [Test]
    public void Analyze_WhenIfContainsNestedIf_ReportsDilcore002()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.NestedIf);

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.Nesting);
    }

    [Test]
    public void Analyze_WhenMethodHasSingleIf_DoesNotReportDilcore002()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.SingleIf);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.Nesting);
    }

    [Test]
    public void Analyze_WhenIfHasElseBranch_DoesNotReportDilcore002()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.IfElse);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.Nesting);
    }

    [Test]
    public void Analyze_WhenTryHasCatch_DoesNotReportDilcore002()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TryCatch);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.Nesting);
    }
}