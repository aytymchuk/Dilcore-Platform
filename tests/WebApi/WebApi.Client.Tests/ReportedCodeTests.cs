namespace Dilcore.WebApi.Client.Tests;

[TestFixture]
public class ReportedCodeTests
{
    [Test]
    public void FromStatusCode_WithACodeFromTheApi_ReportsIt()
    {
        // Act
        var error = ApiError.FromStatusCode(404, errorCode: ProblemDetailsConstants.NotFound);

        // Assert
        error.ReportedCode.ShouldBe(ProblemDetailsConstants.NotFound);
    }

    [Test]
    public void FromStatusCode_WithoutACode_ReportsNone()
    {
        // Act
        var error = ApiError.FromStatusCode(404);

        // Assert
        error.Code.ShouldBe(ProblemDetailsConstants.NotFound);
        error.ReportedCode.ShouldBeNull();
    }
}