namespace Dilcore.Analyzers.Tests;

public class OneTypePerFileAnalyzerTests
{
    [Test]
    public void Analyze_WhenFileDeclaresTwoTypes_ReportsDilcore004()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TwoTypes);

        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.OneTypePerFile);
    }

    [Test]
    public void Analyze_WhenFileDeclaresOneType_DoesNotReportDilcore004()
    {
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.OneType);

        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.OneTypePerFile);
    }
}
