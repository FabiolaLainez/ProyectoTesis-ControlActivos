namespace AssetManager.Application.Common;

/// <summary>Política de contraseñas compartida por la configuración de Identity y los validadores.</summary>
public static class PoliticaPassword
{
    public const int LongitudMinima = 8;
    public const bool RequiereMayuscula = true;
    public const bool RequiereMinuscula = true;
    public const bool RequiereDigito = true;
    public const bool RequiereCaracterEspecial = true;

    public const string MensajeLongitud = "La contraseña debe tener al menos 8 caracteres.";
    public const string MensajeMayuscula = "La contraseña debe incluir al menos una letra mayúscula.";
    public const string MensajeMinuscula = "La contraseña debe incluir al menos una letra minúscula.";
    public const string MensajeDigito = "La contraseña debe incluir al menos un número.";
    public const string MensajeCaracterEspecial = "La contraseña debe incluir al menos un símbolo.";
}
