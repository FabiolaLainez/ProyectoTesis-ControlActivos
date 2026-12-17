namespace AssetManager.Application.Common;

/// <summary>
/// Lista blanca de dominios de correo aceptados por el sistema. Se configura en
/// <c>Seguridad:DominiosCorreoPermitidos</c> con los dominios separados por ';' o ','.
/// </summary>
public sealed class OpcionesDominiosCorreo
{
    /// <summary>Clave de configuración (dentro de la sección <c>Seguridad</c>).</summary>
    public const string Clave = "Seguridad:DominiosCorreoPermitidos";

    /// <summary>Valor usado cuando la configuración no define dominios.</summary>
    public const string ValorPorDefecto = "hospitalbendana.com;gmail.com;outlook.com";

    private string _dominios = ValorPorDefecto;

    /// <summary>Dominios aceptados, separados por ';' o ','. Un valor vacío vuelve al predeterminado.</summary>
    public string Dominios
    {
        get => _dominios;
        set => _dominios = string.IsNullOrWhiteSpace(value) ? ValorPorDefecto : value;
    }

    /// <summary>Dominios de <see cref="Dominios"/> ya separados, sin espacios y sin duplicados.</summary>
    public IReadOnlyList<string> ListaDominios => ListaCorreos.Separar(_dominios);

    /// <summary>
    /// Indica si el dominio de <paramref name="correo"/> pertenece a la lista blanca.
    /// Los correos sin '@' se aceptan aquí: de su formato ya se encarga
    /// <c>EmailAddress()</c>, así el formulario solo muestra un mensaje de error.
    /// </summary>
    /// <param name="correo">Correo electrónico a comprobar.</param>
    /// <returns><c>true</c> si el dominio está permitido o si todavía no hay dominio que comprobar.</returns>
    public bool DominioPermitido(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
        {
            return true;
        }

        var posicionArroba = correo.LastIndexOf('@');
        if (posicionArroba <= 0 || posicionArroba == correo.Length - 1)
        {
            return true;
        }

        var dominio = correo[(posicionArroba + 1)..].Trim();
        return ListaDominios.Any(
            permitido => string.Equals(permitido, dominio, StringComparison.OrdinalIgnoreCase));
    }
}
