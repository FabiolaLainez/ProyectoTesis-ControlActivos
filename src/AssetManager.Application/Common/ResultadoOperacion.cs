namespace AssetManager.Application.Common;

public sealed record ResultadoOperacion(
    bool Exito,
    string? Mensaje = null,
    IReadOnlyList<string>? Errores = null)
{
    public static ResultadoOperacion Ok(string? mensaje = null) => new(true, mensaje);

    public static ResultadoOperacion Error(string mensaje, IReadOnlyList<string>? errores = null) =>
        new(false, mensaje, errores);
}
