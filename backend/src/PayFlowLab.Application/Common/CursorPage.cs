namespace PayFlowLab.Application.Common;

/// <summary>
/// One page of a cursor-paged list. Pass <see cref="NextCursor"/> back to read the next page;
/// it is null on the last page.
/// </summary>
public sealed record CursorPage<T>(IReadOnlyList<T> Items, int PageSize, string? NextCursor)
{
    public bool HasMore => NextCursor is not null;
}
