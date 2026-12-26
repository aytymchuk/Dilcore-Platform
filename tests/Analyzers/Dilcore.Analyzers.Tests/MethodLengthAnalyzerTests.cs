namespace Dilcore.Analyzers.Tests;

public class MethodLengthAnalyzerTests
{
    [Test]
    public void Analyze_WhenMethodExceedsTwentyLines_ReportsDilcore003()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.CreateLongMethod(21));

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.MethodLength);
    }

    [Test]
    public void Analyze_WhenMethodHasTwentyLines_DoesNotReportDilcore003()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.CreateLongMethod(20));

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.MethodLength);
    }
}
