namespace Dilcore.WebApp.Bff.Constants;

/// <summary>What the browser is told when the text of the API is not for it.</summary>
internal static class ErrorMessages
{
    public const string General = "Something went wrong. Try again.";
    public const string Forbidden = "You do not have access to this.";
    public const string NotSignedIn = "You are not signed in.";
    public const string NotAllowed = "This request is not allowed.";
    public const string TooSlow = "The server took too long to answer.";
    public const string Unreachable = "The server could not be reached.";
    public const string NotSetUp = "The server is not set up.";
    public const string UnreadableRequest = "The request could not be read.";
    public const string UnknownWorkspace = "The workspace was not found.";
    public const string Cancelled = "The request was cancelled.";
}