using AssetManager.Application.Common;

namespace AssetManager.Web.Services;

/// <summary>
/// Validación y almacenamiento de los archivos que se suben desde la
/// configuración general (logos), desde la ficha del activo (imágenes) y
/// desde la tarjeta de factura (PDF).
/// </summary>
public sealed class ArchivoImagenService
{
    public const long TamanoMaximoBytes = 2 * 1024 * 1024;

    public const long TamanoMaximoActivoBytes = 5 * 1024 * 1024;

    public const long TamanoMaximoFacturaBytes = 10 * 1024 * 1024;

    private const string CarpetaLogos = "uploads/logos";

    private const string CarpetaFacturas = "facturas";

    private static readonly HashSet<string> ExtensionesPermitidas =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".webp" };

    private static readonly HashSet<string> ExtensionesActivo =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };

    private static readonly HashSet<string> ExtensionesFactura =
        new(StringComparer.OrdinalIgnoreCase) { ".pdf" };

    private readonly IWebHostEnvironment _entorno;

    public ArchivoImagenService(IWebHostEnvironment entorno)
    {
        _entorno = entorno;
    }

    /// <summary>Valida tamaño, extensión y firma del archivo. Nunca lanza excepciones.</summary>
    public ResultadoOperacion Validar(IFormFile archivo)
    {
        if (archivo.Length <= 0)
        {
            return ResultadoOperacion.Error("El archivo está vacío.");
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            return ResultadoOperacion.Error(
                $"La imagen no puede superar los {TamanoMaximoBytes / (1024 * 1024)} MB.");
        }

        var extension = Path.GetExtension(archivo.FileName);

        if (!ExtensionesPermitidas.Contains(extension))
        {
            return ResultadoOperacion.Error(
                "Formato no permitido. Use una imagen PNG, JPG, GIF o WEBP.");
        }

        if (!TieneFirmaValida(archivo, extension))
        {
            return ResultadoOperacion.Error("El archivo no parece una imagen válida.");
        }

        return ResultadoOperacion.Ok();
    }

    /// <summary>
    /// Valida una imagen de un activo antes de guardarla en disco (tamaño, extensión
    /// y firma del archivo). Nunca lanza excepciones.
    /// </summary>
    public ResultadoOperacion ValidarImagenActivo(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length <= 0)
        {
            return ResultadoOperacion.Error("La imagen está vacía.");
        }

        if (archivo.Length > TamanoMaximoActivoBytes)
        {
            return ResultadoOperacion.Error(
                $"La imagen no puede superar los {TamanoMaximoActivoBytes / (1024 * 1024)} MB.");
        }

        var extension = Path.GetExtension(archivo.FileName);

        if (!ExtensionesActivo.Contains(extension))
        {
            return ResultadoOperacion.Error("Formato no permitido. Use una imagen PNG, JPG o WEBP.");
        }

        if (!TieneFirmaValida(archivo, extension))
        {
            return ResultadoOperacion.Error("El archivo no parece una imagen válida.");
        }

        return ResultadoOperacion.Ok();
    }

    /// <summary>
    /// Valida el PDF de una factura antes de guardarlo en disco (tamaño,
    /// extensión y firma del archivo). Nunca lanza excepciones.
    /// </summary>
    public ResultadoOperacion ValidarFactura(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length <= 0)
        {
            return ResultadoOperacion.Error("El archivo de la factura está vacío.");
        }

        if (archivo.Length > TamanoMaximoFacturaBytes)
        {
            return ResultadoOperacion.Error(
                $"El PDF de la factura no puede superar los {TamanoMaximoFacturaBytes / (1024 * 1024)} MB.");
        }

        var extension = Path.GetExtension(archivo.FileName);

        if (!ExtensionesFactura.Contains(extension))
        {
            return ResultadoOperacion.Error("Formato no permitido. La factura debe ser un archivo PDF.");
        }

        if (!TieneFirmaValida(archivo, extension))
        {
            return ResultadoOperacion.Error("El archivo no parece un PDF válido.");
        }

        return ResultadoOperacion.Ok();
    }

    /// <summary>Guarda el logo en wwwroot/uploads/logos y devuelve su ruta relativa.</summary>
    public async Task<(ResultadoOperacion Resultado, string? RutaRelativa)> GuardarLogoAsync(
        IFormFile archivo,
        CancellationToken cancellationToken = default)
    {
        var validacion = Validar(archivo);

        if (!validacion.Exito)
        {
            return (validacion, null);
        }

        try
        {
            var carpeta = Path.Combine(_entorno.WebRootPath, "uploads", "logos");
            Directory.CreateDirectory(carpeta);

            var nombre = $"{Guid.NewGuid():N}{Path.GetExtension(archivo.FileName).ToLowerInvariant()}";
            var destino = Path.Combine(carpeta, nombre);

            await using (var stream = new FileStream(destino, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await archivo.CopyToAsync(stream, cancellationToken);
            }

            return (ResultadoOperacion.Ok(), $"{CarpetaLogos}/{nombre}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (ResultadoOperacion.Error("No se pudo guardar el logo en el servidor."), null);
        }
    }

    /// <summary>
    /// Guarda las imágenes de un activo en {carpetaBase}/{codigo} y devuelve las rutas
    /// relativas que se registran en la base de datos. Si alguna imagen falla, se
    /// eliminan las ya guardadas en esta operación.
    /// </summary>
    public async Task<(ResultadoOperacion Resultado, IReadOnlyList<string> Rutas)> GuardarActivoImagenesAsync(
        IReadOnlyList<IFormFile> archivos,
        string carpetaBase,
        string codigoActivo,
        CancellationToken cancellationToken = default)
    {
        var rutas = new List<string>();
        var carpetaCodigo = SanitizarNombreCarpeta(codigoActivo);

        if (string.IsNullOrWhiteSpace(carpetaCodigo) || string.IsNullOrWhiteSpace(carpetaBase))
        {
            return (
                ResultadoOperacion.Error("El código del activo o la carpeta de imágenes no es válida."),
                rutas);
        }

        string carpeta;

        try
        {
            carpeta = Path.Combine(carpetaBase, carpetaCodigo);
            Directory.CreateDirectory(carpeta);
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return (
                ResultadoOperacion.Error(
                    "No se pudo crear la carpeta de imágenes del activo. Verifique la ruta de imágenes en Configuración."),
                rutas);
        }

        foreach (var archivo in archivos)
        {
            var validacion = ValidarImagenActivo(archivo);

            if (!validacion.Exito)
            {
                EliminarImagenesActivo(carpetaBase, rutas);
                return (validacion, []);
            }

            var nombre = $"{Guid.NewGuid():N}{Path.GetExtension(archivo.FileName).ToLowerInvariant()}";

            try
            {
                var destino = Path.Combine(carpeta, nombre);

                await using (var stream = new FileStream(destino, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await archivo.CopyToAsync(stream, cancellationToken);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                EliminarImagenesActivo(carpetaBase, rutas);
                return (ResultadoOperacion.Error("No se pudo guardar la imagen en el servidor."), []);
            }

            rutas.Add($"{carpetaCodigo}/{nombre}");
        }

        return (ResultadoOperacion.Ok(), rutas);
    }

    /// <summary>
    /// Guarda el PDF de la factura de un activo en {carpetaBase}/facturas/{codigo}
    /// y devuelve su ruta relativa, que se registra en el activo. Un solo PDF
    /// por activo: si ya existía, el controlador elimina la ruta anterior.
    /// </summary>
    public async Task<(ResultadoOperacion Resultado, string? RutaRelativa)> GuardarFacturaActivoAsync(
        IFormFile archivo,
        string carpetaBase,
        string codigoActivo,
        CancellationToken cancellationToken = default)
    {
        var validacion = ValidarFactura(archivo);

        if (!validacion.Exito)
        {
            return (validacion, null);
        }

        var carpetaCodigo = SanitizarNombreCarpeta(codigoActivo);

        if (string.IsNullOrWhiteSpace(carpetaCodigo) || string.IsNullOrWhiteSpace(carpetaBase))
        {
            return (
                ResultadoOperacion.Error("El código del activo o la carpeta de archivos no es válida."),
                null);
        }

        string carpeta;

        try
        {
            carpeta = Path.Combine(carpetaBase, CarpetaFacturas, carpetaCodigo);
            Directory.CreateDirectory(carpeta);
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return (
                ResultadoOperacion.Error(
                    "No se pudo crear la carpeta de facturas del activo. Verifique la ruta de archivos en Configuración."),
                null);
        }

        var nombre = $"{Guid.NewGuid():N}.pdf";

        try
        {
            var destino = Path.Combine(carpeta, nombre);

            await using (var stream = new FileStream(destino, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await archivo.CopyToAsync(stream, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (ResultadoOperacion.Error("No se pudo guardar el PDF de la factura en el servidor."), null);
        }

        return (ResultadoOperacion.Ok(), $"{CarpetaFacturas}/{carpetaCodigo}/{nombre}");
    }

    /// <summary>
    /// Elimina el PDF de la factura de un activo. Ignora rutas que no sean de
    /// facturas o que queden fuera de la carpeta configurada.
    /// </summary>
    public void EliminarFacturaActivo(string carpetaBase, string? rutaRelativa)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa))
        {
            return;
        }

        var normalizada = rutaRelativa.Replace('\\', '/').TrimStart('~', '/');

        if (!normalizada.StartsWith($"{CarpetaFacturas}/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        EliminarImagenesActivo(carpetaBase, [normalizada]);
    }

    /// <summary>
    /// Elimina imágenes de activos guardadas bajo <paramref name="carpetaBase"/>.
    /// Ignora rutas que queden fuera de esa carpeta o sean inválidas.
    /// </summary>
    public void EliminarImagenesActivo(string carpetaBase, IEnumerable<string> rutas)
    {
        if (string.IsNullOrWhiteSpace(carpetaBase))
        {
            return;
        }

        string baseCompleta;

        try
        {
            baseCompleta = Path.GetFullPath(carpetaBase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            return;
        }

        foreach (var ruta in rutas)
        {
            if (string.IsNullOrWhiteSpace(ruta) || ruta.Contains("..", StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                var normalizada = ruta.Replace('\\', '/').TrimStart('~', '/');
                var destino = Path.GetFullPath(Path.Combine(
                    baseCompleta,
                    normalizada.Replace('/', Path.DirectorySeparatorChar)));

                if (!destino.StartsWith(
                        baseCompleta + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (File.Exists(destino))
                {
                    File.Delete(destino);
                }
            }
            catch (Exception ex) when (
                ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
            {
                // Un archivo huérfano no debe impedir guardar el activo.
            }
        }
    }

    /// <summary>Convierte el código del activo en un nombre de carpeta seguro.</summary>
    private static string SanitizarNombreCarpeta(string? valor) =>
        new string((valor ?? string.Empty)
            .Trim()
            .Select(caracter => char.IsLetterOrDigit(caracter) || caracter is '-' or '_' ? caracter : '_')
            .ToArray());

    /// <summary>Elimina un logo almacenado localmente. Ignora rutas externas o inválidas.</summary>
    public void EliminarLogo(string? rutaRelativa)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa))
        {
            return;
        }

        var normalizada = rutaRelativa.Replace('\\', '/').TrimStart('~', '/');

        if (!normalizada.StartsWith($"{CarpetaLogos}/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            var destino = Path.Combine(
                _entorno.WebRootPath,
                normalizada.Replace('/', Path.DirectorySeparatorChar));

            if (File.Exists(destino))
            {
                File.Delete(destino);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Un archivo huérfano no debe impedir guardar la configuración.
        }
    }

    private static bool TieneFirmaValida(IFormFile archivo, string extension)
    {
        Span<byte> cabecera = stackalloc byte[12];
        int leidos;

        try
        {
            using var stream = archivo.OpenReadStream();
            leidos = stream.Read(cabecera);
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException)
        {
            return false;
        }

        if (leidos < 4)
        {
            return false;
        }

        return extension.ToLowerInvariant() switch
        {
            ".png" => cabecera[0] == 0x89 && cabecera[1] == 0x50 && cabecera[2] == 0x4E && cabecera[3] == 0x47,
            ".jpg" or ".jpeg" => cabecera[0] == 0xFF && cabecera[1] == 0xD8 && cabecera[2] == 0xFF,
            ".gif" => cabecera[0] == 0x47 && cabecera[1] == 0x49 && cabecera[2] == 0x46 && cabecera[3] == 0x38,
            ".webp" => leidos >= 12
                && cabecera[0] == 0x52 && cabecera[1] == 0x49 && cabecera[2] == 0x46 && cabecera[3] == 0x46
                && cabecera[8] == 0x57 && cabecera[9] == 0x45 && cabecera[10] == 0x42 && cabecera[11] == 0x50,
            ".pdf" => cabecera[0] == 0x25 && cabecera[1] == 0x50
                && cabecera[2] == 0x44 && cabecera[3] == 0x46,
            _ => false
        };
    }
}
