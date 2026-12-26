namespace Dilcore.Analyzers.Tests;

public class MethodLengthAnalyzerTests
{
    [Test]
    public void Analyze_WhenMethodExceedsTwentyLines_ReportsDilcore003()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.CreateLongMethod(21));

        // Assert
        diagnostics.ShouldContain(d => d.Id == DiagnosticIds.MethodLength);
    }

    [Test]
    public void Analyze_WhenMethodHasTwentyLines_DoesNotReportDilcore003()
    {
        // Act
        var diagnostics = AnalyzerTestHost.GetDiagnostics(Sources.CreateLongMethod(20));

        // Assert
        diagnostics.ShouldNotContain(d => d.Id == DiagnosticIds.MethodLength);
    }
}