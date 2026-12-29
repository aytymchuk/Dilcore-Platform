namespace Dilcore.WebApp.Bff.Errors;

/// <summary>What stands in the way of a change. The list may be shorter than the total.</summary>
internal sealed record BlockerList(int Total, IReadOnlyList<BlockerItem> Items);