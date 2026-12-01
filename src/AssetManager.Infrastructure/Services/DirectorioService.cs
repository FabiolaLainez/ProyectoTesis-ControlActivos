using AssetManager.Application.Common;
using AssetManager.Application.Interfaces;

namespace AssetManager.Infrastructure.Services;

public sealed class DirectorioService : IDirectorioService
{
    public bool ExisteOCreable(string ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta))
        {
            return false;
        }

        try
        {
            var rutaNormalizada = ruta.Trim();

            if (!Path.IsPathFullyQualified(rutaNormalizada))
            {
                return false;
            }

            if (File.Exists(rutaNormalizada))
            {
                return false;
            }

            if (Directory.Exists(rutaNormalizada))
            {
                return true;
            }

            Directory.CreateDirectory(rutaNormalizada);
            return Directory.Exists(rutaNormalizada);
        }
        catch (Exception ex) when (ex is IOException
                                   or UnauthorizedAccessException
                                   or ArgumentException
                                   or NotSupportedException
                                   or PathTooLongException
                                   or System.Security.SecurityException)
        {
            return false;
        }
    }

    public async Task<ResultadoOperacion> GuardarArchivoAsync(
        string rutaCarpeta,
        string nombreArchivo,
        Stream contenido,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rutaCarpeta))
        {
            return ResultadoOperacion.Error("La ruta de imágenes no está configurada.");
        }

        var nombre = Path.GetFileName(nombreArchivo);

        if (string.IsNullOrWhiteSpace(nombre))
        {
            return ResultadoOperacion.Error("El nombre del archivo no es válido.");
        }

        try
        {
            var carpeta = rutaCarpeta.Trim();

            if (!Path.IsPathFullyQualified(carpeta))
            {
                return ResultadoOperacion.Error("La ruta de imágenes debe ser una ruta absoluta del servidor.");
            }

            Directory.CreateDirectory(carpeta);

            var destino = Path.Combine(carpeta, nombre);

            await using var archivo = new FileStream(
                destino,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None);

            await contenido.CopyToAsync(archivo, cancellationToken);

            return ResultadoOperacion.Ok(destino);
        }
        catch (Exception ex) when (ex is IOException
                                   or UnauthorizedAccessException
                                   or ArgumentException
                                   or NotSupportedException
                                   or PathTooLongException
                                   or System.Security.SecurityException)
        {
            return ResultadoOperacion.Error(
                "No se pudo guardar el archivo en la ruta indicada. Verifique la ruta y los permisos del servidor.");
        }
    }
}
