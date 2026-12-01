using AssetManager.Application.Dtos.Catalogos;

namespace AssetManager.Web.Models;

/// <summary>Pantalla de gestión de un catálogo de activos.</summary>
public sealed class CatalogoViewModel
{
    public TipoCatalogo Tipo { get; set; }

    /// <summary>Nombre visible del catálogo (Estados, Marcas, Líneas, Proveedores).</summary>
    public string Titulo { get; set; } = string.Empty;

    public IReadOnlyList<CatalogoItemDto> Items { get; set; } = [];

    /// <summary>Datos del formulario; <see cref="CatalogoFormDto.Id"/> es null en un alta.</summary>
    public CatalogoFormDto Formulario { get; set; } = new();
}
