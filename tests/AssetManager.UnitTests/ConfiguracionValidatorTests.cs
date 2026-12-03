using AssetManager.Application.Dtos.Configuracion;
using AssetManager.Application.Validators;
using AssetManager.Infrastructure.Services;

namespace AssetManager.UnitTests;

public sealed class ConfiguracionValidatorTests
{
    private readonly ConfiguracionValidator _validador =
        new(new DirectorioService());

    [Fact]
    public async Task Ruta_inexistente_pero_creable_es_valida_y_se_crea()
    {
        var ruta = Path.Combine(
            Path.GetTempPath(),
            "AssetManagerTests",
            Guid.NewGuid().ToString("N"));

        try
        {
            var resultado = await _validador.ValidateAsync(CrearDto(ruta));

            Assert.True(resultado.IsValid);
            Assert.True(Directory.Exists(ruta));
        }
        finally
        {
            if (Directory.Exists(ruta))
            {
                Directory.Delete(ruta, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Ruta_relativa_es_rechazada()
    {
        var resultado = await _validador.ValidateAsync(CrearDto("fotos/activos"));

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("no existe", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Ruta_que_apunta_a_un_archivo_es_rechazada()
    {
        var archivo = Path.Combine(Path.GetTempPath(), $"assetmanager-{Guid.NewGuid():N}.tmp");
        await File.WriteAllTextAsync(archivo, "contenido");

        try
        {
            var resultado = await _validador.ValidateAsync(CrearDto(archivo));

            Assert.False(resultado.IsValid);
            Assert.Contains(
                resultado.Errors,
                error => error.ErrorMessage.Contains("no existe", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            File.Delete(archivo);
        }
    }

    [Fact]
    public async Task Nombre_de_empresa_es_obligatorio()
    {
        var dto = CrearDto(Path.GetTempPath());
        dto.NombreEmpresa = " ";

        var resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("nombre de la empresa", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Anios_de_vida_util_fuera_de_rango_son_rechazados()
    {
        var dto = CrearDto(Path.GetTempPath());
        dto.AniosVidaUtil = 0;

        var resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("años de vida útil", StringComparison.OrdinalIgnoreCase));

        dto.AniosVidaUtil = 101;
        resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public async Task Lista_de_correos_de_notificacion_valida_es_aceptada()
    {
        var dto = CrearDto(Path.GetTempPath());
        dto.EmailsNotificacionBajas =
            "jefe@hospitalbendana.com; af@hospitalbendana.com, otro@hospitalbendana.com";

        var resultado = await _validador.ValidateAsync(dto);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public async Task Lista_de_correos_con_direcciones_invalidas_es_rechazada()
    {
        var dto = CrearDto(Path.GetTempPath());
        dto.EmailsNotificacionBajas = "jefe@hospitalbendana.com; no-es-un-correo";

        var resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("jefes de área", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Lista_de_correos_vacia_es_aceptada()
    {
        var dto = CrearDto(Path.GetTempPath());
        dto.EmailsNotificacionBajas = "  ";

        var resultado = await _validador.ValidateAsync(dto);

        Assert.True(resultado.IsValid);
    }

    private static ConfiguracionGeneralDto CrearDto(string rutaImagenes) => new()
    {
        NombreEmpresa = "Mi Empresa",
        ImagenesPath = rutaImagenes
    };
}
