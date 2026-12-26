namespace Dilcore.Analyzers.Tests;

public class OneTypePerFileAnalyzerTests
{
    [Test]
    public void Analyze_WhenFileDeclaresTwoTypes_ReportsDilcore004()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.TwoTypes);

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.OneTypePerFile);
    }

    [Test]
    public void Analyze_WhenFileDeclaresOneType_DoesNotReportDilcore004()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.OneType);

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.OneTypePerFile);
    }
}