using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.Extensions.Configuration;

namespace AssetManager.IntegrationTests;

public sealed class ConfiguracionObligatoriaTests : IntegrationTestBase
{
    [Theory]
    [InlineData("Email:Remitente")]
    [InlineData("Seed:AdminEmail")]
    public async Task Sin_la_clave_obligatoria_la_aplicacion_no_arranca(string clave)
    {
        using var factory = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuracion) =>
                configuracion.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [clave] = string.Empty
                })));

        var excepcion = await Assert.ThrowsAnyAsync<Exception>(
            () => Task.Run(() => factory.CreateClient()));

        Assert.Contains(clave, excepcion.ToString(), StringComparison.OrdinalIgnoreCase);
    }
}
