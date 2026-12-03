namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// One page of a listing.
/// </summary>
/// <typeparam name="T">The kind of item.</typeparam>
/// <param name="Items">The items of the page.</param>
/// <param name="NextCursor">The cursor of the next page, or <see langword="null"/> on the last page.</param>
public sealed record UpCloudPage<T>(IReadOnlyList<T> Items, string? NextCursor);
