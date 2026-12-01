using AssetManager.Application.Common;

namespace AssetManager.Application.Interfaces;

/// <summary>Operaciones sobre rutas de directorios en el servidor.</summary>
public interface IDirectorioService
{
    /// <summary>Indica si la ruta es un directorio existente o puede crearse. Nunca lanza excepciones.</summary>
    bool ExisteOCreable(string ruta);

    /// <summary>
    /// Guarda un archivo dentro de la carpeta indicada, creándola si no existe.
    /// Devuelve un resultado con la ruta final del archivo. Nunca lanza excepciones.
    /// </summary>
    Task<ResultadoOperacion> GuardarArchivoAsync(
        string rutaCarpeta,
        string nombreArchivo,
        Stream contenido,
        CancellationToken cancellationToken = default);
}
