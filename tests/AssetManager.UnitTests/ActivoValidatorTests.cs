using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Validators;

namespace AssetManager.UnitTests;

public sealed class ActivoValidatorTests
{
    private readonly ActivoValidator _validador = new();

    [Fact]
    public void Activo_valido_es_aceptado()
    {
        var resultado = _validador.Validate(CrearValido());

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData(nameof(ActivoFormDto.Codigo))]
    [InlineData(nameof(ActivoFormDto.CodigoInventario))]
    [InlineData(nameof(ActivoFormDto.DescripcionEquipo))]
    [InlineData(nameof(ActivoFormDto.CentroCostosDepartamento))]
    [InlineData(nameof(ActivoFormDto.Ubicacion))]
    [InlineData(nameof(ActivoFormDto.Marca))]
    [InlineData(nameof(ActivoFormDto.Estado))]
    [InlineData(nameof(ActivoFormDto.Linea))]
    [InlineData(nameof(ActivoFormDto.Tipo))]
    [InlineData(nameof(ActivoFormDto.Responsable))]
    public void Campos_obligatorios_son_rechazados(string propiedad)
    {
        var activo = CrearValido();
        VaciarPropiedad(activo, propiedad);

        var resultado = _validador.Validate(activo);

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, error => error.PropertyName == propiedad);
    }

    [Fact]
    public void Codigo_inventario_con_ceros_a_la_izquierda_es_aceptado()
    {
        var activo = CrearValido();
        activo.Codigo = "37";
        activo.CodigoInventario = "00037";

        var resultado = _validador.Validate(activo);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Codigo_inventario_que_no_corresponde_al_codigo_es_rechazado()
    {
        var activo = CrearValido();
        activo.Codigo = "371";
        activo.CodigoInventario = "00372";

        var resultado = _validador.Validate(activo);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(ActivoFormDto.CodigoInventario)
                && error.ErrorMessage.Contains("5 dígitos", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("0037 10")]
    [InlineData("0037$10")]
    [InlineData("0037_10")]
    public void Codigo_inventario_con_caracteres_invalidos_es_rechazado(string codigo)
    {
        var activo = CrearValido();
        activo.CodigoInventario = codigo;

        var resultado = _validador.Validate(activo);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("letras, números y guiones", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Codigo_inventario_de_mas_de_20_caracteres_es_rechazado()
    {
        var activo = CrearValido();
        activo.CodigoInventario = new string('1', 21);

        var resultado = _validador.Validate(activo);

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, error => error.PropertyName == nameof(ActivoFormDto.CodigoInventario));
    }

    [Fact]
    public void Codigo_de_mas_de_50_caracteres_es_rechazado()
    {
        var activo = CrearValido();
        activo.Codigo = new string('A', 51);

        var resultado = _validador.Validate(activo);

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, error => error.PropertyName == nameof(ActivoFormDto.Codigo));
    }

    [Fact]
    public void Fecha_de_factura_futura_es_rechazada()
    {
        var activo = CrearValido();
        activo.FechaFactura = DateTime.Today.AddDays(1);

        var resultado = _validador.Validate(activo);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(ActivoFormDto.FechaFactura)
                && error.ErrorMessage.Contains(
                    "no puede ser posterior a hoy",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Fecha_de_factura_de_hoy_es_aceptada()
    {
        var activo = CrearValido();
        activo.FechaFactura = DateTime.Today;

        var resultado = _validador.Validate(activo);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Unidad_es_opcional()
    {
        var activo = CrearValido();
        activo.Unidad = null;

        var resultado = _validador.Validate(activo);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Datos_de_factura_son_opcionales()
    {
        var activo = CrearValido();
        activo.NumeroFactura = null;
        activo.FechaFactura = null;
        activo.NombreProveedor = null;

        var resultado = _validador.Validate(activo);

        Assert.True(resultado.IsValid);
    }

    private static ActivoFormDto CrearValido() => new()
    {
        Codigo = "371",
        CodigoInventario = "00371",
        DescripcionEquipo = "Monitor de signos vitales",
        Unidad = "Unidad",
        CentroCostosDepartamento = "Enfermería",
        Ubicacion = "Piso 2, Sala 204",
        Modelo = "IntelliVue MX40",
        Serie = "PH-2024-001",
        Marca = "Philips",
        Estado = "Operativo",
        Linea = "Mobiliario y equipo médico",
        Tipo = "Propio",
        Responsable = "María López",
        NumeroFactura = "FAC-2024-001",
        FechaFactura = new DateTime(2024, 3, 15),
        NombreProveedor = "Distribuidora Médica Central"
    };

    private static void VaciarPropiedad(ActivoFormDto activo, string propiedad)
    {
        var informacion = typeof(ActivoFormDto).GetProperty(propiedad)
            ?? throw new InvalidOperationException($"No existe la propiedad '{propiedad}'.");

        informacion.SetValue(
            activo,
            informacion.PropertyType == typeof(string) ? string.Empty : null);
    }
}
