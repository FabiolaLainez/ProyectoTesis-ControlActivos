using System.ComponentModel.DataAnnotations;

namespace AssetManager.Application.Dtos.Catalogos;

/// <summary>Catálogos administrables del módulo de activos.</summary>
public enum TipoCatalogo
{
    Estado,
    Marca,
    Linea,
    Proveedor,
    Departamento
}

/// <summary>Fila de un catálogo.</summary>
public sealed class CatalogoItemDto
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cuenta de departamento; solo se usa en el catálogo de departamentos.</summary>
    public string? CuentaDepartamento { get; set; }
}

/// <summary>Datos del formulario de alta o edición de un elemento de catálogo.</summary>
public sealed class CatalogoFormDto
{
    public TipoCatalogo Tipo { get; set; }

    /// <summary>Id del elemento que se edita; null cuando es un alta.</summary>
    public int? Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cuenta de departamento; solo se usa en el catálogo de departamentos.</summary>
    [StringLength(20, ErrorMessage = "La cuenta de departamento no puede superar los 20 caracteres.")]
    [Display(Name = "Cuenta de departamento")]
    public string? CuentaDepartamento { get; set; }
}

/// <summary>Nombre visible de cada catálogo.</summary>
public static class TipoCatalogoExtensions
{
    public static string Titulo(this TipoCatalogo tipo) => tipo switch
    {
        TipoCatalogo.Estado => "Estados",
        TipoCatalogo.Marca => "Marcas",
        TipoCatalogo.Linea => "Líneas",
        TipoCatalogo.Proveedor => "Proveedores",
        TipoCatalogo.Departamento => "Departamentos",
        _ => "Catálogos"
    };
}
