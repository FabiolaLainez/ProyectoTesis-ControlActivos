using AssetManager.Application.Calculos;

namespace AssetManager.UnitTests;

public sealed class VidaUtilCalculadoraTests
{
    [Fact]
    public void La_fecha_de_fin_es_la_de_factura_mas_los_anios()
    {
        var resultado = VidaUtilCalculadora.CalcularFechaFin(new DateTime(2024, 3, 15), 5);

        Assert.Equal(new DateTime(2029, 3, 15), resultado);
    }

    [Fact]
    public void La_fecha_de_fin_suma_anios_bisiestos_correctamente()
    {
        var resultado = VidaUtilCalculadora.CalcularFechaFin(new DateTime(2024, 2, 29), 5);

        // DateTime.AddYears recorta al28 de febrero cuando el año no es bisiesto.
        Assert.Equal(new DateTime(2029, 2, 28), resultado);
    }

    [Fact]
    public void Los_dias_restantes_se_calculan_sobre_las_fechas()
    {
        var hoy = new DateTime(2026, 12, 1);

        Assert.Equal(
            30,
            VidaUtilCalculadora.CalcularDiasRestantes(new DateTime(2026, 12, 31), hoy));
        Assert.Equal(
            -5,
            VidaUtilCalculadora.CalcularDiasRestantes(new DateTime(2026, 11, 26), hoy));
    }

    [Fact]
    public void Alerta_cuando_faltan_exactamente_30_dias()
    {
        var hoy = new DateTime(2026, 12, 1);
        var fechaFin = hoy.AddDays(30);

        Assert.True(VidaUtilCalculadora.DebeAlertar(fechaFin, hoy));
    }

    [Fact]
    public void No_alerta_cuando_faltan_mas_de_30_dias()
    {
        var hoy = new DateTime(2026, 12, 1);
        var fechaFin = hoy.AddDays(31);

        Assert.False(VidaUtilCalculadora.DebeAlertar(fechaFin, hoy));
    }

    [Fact]
    public void Alerta_cuando_la_fecha_de_fin_ya_paso()
    {
        var hoy = new DateTime(2026, 12, 1);
        var fechaFin = hoy.AddYears(-2);

        Assert.True(VidaUtilCalculadora.DebeAlertar(fechaFin, hoy));
    }

    [Fact]
    public void Sin_fecha_de_fin_no_alerta()
    {
        Assert.False(VidaUtilCalculadora.DebeAlertar(null, DateTime.UtcNow));
    }
}
