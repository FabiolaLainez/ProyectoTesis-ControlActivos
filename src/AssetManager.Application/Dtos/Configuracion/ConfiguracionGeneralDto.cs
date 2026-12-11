using System.ComponentModel.DataAnnotations;

namespace AssetManager.Application.Dtos.Configuracion;

public sealed class ConfiguracionGeneralDto
{
    [Required(ErrorMessage = "El nombre de la empresa es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre no puede superar los 200 caracteres.")]
    [Display(Name = "Nombre de la empresa")]
    public string NombreEmpresa { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "El teléfono no puede superar los 50 caracteres.")]
    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [StringLength(300, ErrorMessage = "La dirección no puede superar los 300 caracteres.")]
    [Display(Name = "Dirección")]
    public string? Direccion { get; set; }

    [EmailAddress(ErrorMessage = "El correo de contacto no es válido.")]
    [StringLength(256)]
    [Display(Name = "Correo de contacto")]
    public string? EmailContacto { get; set; }

    [Required(ErrorMessage = "La ruta de imágenes es obligatoria.")]
    [StringLength(500)]
    [Display(Name = "Ruta de imágenes de activos")]
    public string ImagenesPath { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Ruta o URL del logo")]
    public string? LogoPath { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public string? ModificadoPor { get; set; }
}
