namespace AssetManager.Web.Models;

/// <summary>Datos necesarios para dibujar la barra de paginación de cualquier listado.</summary>
public sealed class PaginacionViewModel
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;

    public int TotalCount { get; init; }

    public string Controller { get; init; } = string.Empty;

    public string Action { get; init; } = "Index";

    public IReadOnlyDictionary<string, string> Filtros { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public int TotalPages => PageSize <= 0
        ? 0
        : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool TieneAnterior => Page > 1;

    public bool TieneSiguiente => Page < TotalPages;

    public int PaginaAnterior => Math.Max(Page - 1, 1);

    public int PaginaSiguiente => Math.Min(Page + 1, Math.Max(TotalPages, 1));

    public Dictionary<string, string> Ruta(int pagina)
    {
        var valores = new Dictionary<string, string>(Filtros, StringComparer.OrdinalIgnoreCase)
        {
            ["page"] = pagina.ToString()
        };

        return valores;
    }
}
