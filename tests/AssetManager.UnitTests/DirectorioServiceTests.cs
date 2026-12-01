using AssetManager.Infrastructure.Services;

namespace AssetManager.UnitTests;

public sealed class DirectorioServiceTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(
        Path.GetTempPath(),
        $"assetmanager-directorio-{Guid.NewGuid():N}");

    [Fact]
    public async Task GuardarArchivo_crea_la_carpeta_y_escribe_el_archivo()
    {
        var servicio = new DirectorioService();
        var contenido = new MemoryStream([1, 2, 3, 4]);

        var resultado = await servicio.GuardarArchivoAsync(_carpeta, "imagen.png", contenido);

        Assert.True(resultado.Exito);
        Assert.Equal(Path.Combine(_carpeta, "imagen.png"), resultado.Mensaje);
        Assert.True(File.Exists(Path.Combine(_carpeta, "imagen.png")));
    }

    [Fact]
    public async Task GuardarArchivo_rechaza_rutas_relativas()
    {
        var servicio = new DirectorioService();
        var contenido = new MemoryStream([1]);

        var resultado = await servicio.GuardarArchivoAsync(
            "carpeta-relativa",
            "imagen.png",
            contenido);

        Assert.False(resultado.Exito);
        Assert.NotNull(resultado.Mensaje);
    }

    [Fact]
    public async Task GuardarArchivo_rechaza_rutas_vacias()
    {
        var servicio = new DirectorioService();

        var resultado = await servicio.GuardarArchivoAsync(
            " ",
            "imagen.png",
            new MemoryStream([1]));

        Assert.False(resultado.Exito);
    }

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }
}
