namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

/// <summary>Turns the page of the address into the part of the list to ask the API for.</summary>
internal static class EntityPaging
{
    public const int PageSize = 20;

    private const int FirstPage = 1;

    // Above this, the number of entities to skip would not fit an int.
    private const int LastPage = int.MaxValue / PageSize;

    // Anything that is not a page number means the first page, as in an address typed by hand.
    public static int ReadPage(string? value)
    {
        if (int.TryParse(value, out var page))
        {
            return Math.Clamp(page, FirstPage, LastPage);
        }

        return FirstPage;
    }

    public static int Skip(int page) => (page - FirstPage) * PageSize;
}