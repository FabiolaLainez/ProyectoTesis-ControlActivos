namespace AssetManager.Application.Common;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool TieneAnterior => Page > 1;

    public bool TieneSiguiente => Page < TotalPages;

    public static PagedResult<T> Vacio(int page = 1, int pageSize = 10) =>
        new([], Math.Max(page, 1), Math.Max(pageSize, 1), 0);
}
