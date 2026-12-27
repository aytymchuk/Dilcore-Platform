namespace Dilcore.WebApp.Bff.Tests;

internal sealed class TestWebRoot : IDisposable
{
    public const string IndexHtml = "<!doctype html><div id=\"root\"></div>";
    public const string AssetPath = "/assets/index-abc123.js";
    public const string AssetBody = "console.log('app')";

    public TestWebRoot()
    {
        Directory.CreateDirectory(System.IO.Path.Combine(Path, "assets"));
        File.WriteAllText(System.IO.Path.Combine(Path, "index.html"), IndexHtml);
        File.WriteAllText(System.IO.Path.Combine(Path, AssetPath.TrimStart('/')), AssetBody);
    }

    public string Path { get; } = Directory.CreateTempSubdirectory("bff-web-root").FullName;

    public void Dispose() => Directory.Delete(Path, recursive: true);
}