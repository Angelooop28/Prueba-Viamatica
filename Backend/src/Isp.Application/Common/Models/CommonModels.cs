using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Common.Models;

public record PagedQuery
{
    private const int MaxPageSize = 100;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;

    public int SafePage => Page < 1 ? 1 : Page;
    public int SafePageSize => PageSize switch
    {
        < 1 => 10,
        > MaxPageSize => MaxPageSize,
        _ => PageSize
    };
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed record BulkImportError(int Row, IReadOnlyList<string> Messages);

public sealed record BulkImportResult(int TotalRows, int Imported, int Failed, IReadOnlyList<BulkImportError> Errors);

public sealed record FileResultDto(byte[] Content, string FileName, string ContentType);

public static class PagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, PagedQuery paging, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((paging.SafePage - 1) * paging.SafePageSize)
            .Take(paging.SafePageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, total, paging.SafePage, paging.SafePageSize);
    }
}

public static class SpreadsheetTemplates
{
    public const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}
