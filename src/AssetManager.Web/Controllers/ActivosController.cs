using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Handlers.Activos;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Extensions;
using AssetManager.Web.Models;
using AssetManager.Web.Security;
using AssetManager.Web.Services;
using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

/// <summary>
/// Catálogo de activos: consulta, creación y edición persistidas en la base de datos.
/// Las imágenes se guardan en la carpeta configurada (Configuración → ImagenesPath)
/// y sus rutas se registran en la tabla ActivoImagenes; el PDF de la factura se
/// guarda en la subcarpeta «facturas» de esa misma ruta y su ruta se registra en
/// el activo (un solo archivo por activo).
/// </summary>
[RequierePermiso(PermisosSistema.ActivosVer)]
public sealed class ActivosController : Controller
{
    private static readonly HashSet<int> TamanosPaginaPermitidos = [10, 20, 50];

    private readonly IActivoService _activos;
    private readonly IQueryHandler<DetalleActivoQuery, DetalleActivoDto?> _detalleHandler;
    private readonly IConfiguracionService _configuracion;
    private readonly IValidator<ActivoFormDto> _activoValidator;
    private readonly ArchivoImagenService _archivos;
    private readonly CodigoBarraService _codigoBarra;

    public ActivosController(
        IActivoService activos,
        IQueryHandler<DetalleActivoQuery, DetalleActivoDto?> detalleHandler,
        IConfiguracionService configuracion,
        IValidator<ActivoFormDto> activoValidator,
        ArchivoImagenService archivos,
        CodigoBarraService codigoBarra)
    {
        _activos = activos;
        _detalleHandler = detalleHandler;
        _configuracion = configuracion;
        _activoValidator = activoValidator;
        _archivos = archivos;
        _codigoBarra = codigoBarra;
    }

    [HttpGet]
    public async Task<IActionResult> Index(ActivoFiltro filtro, CancellationToken cancellationToken)
    {
        if (!TamanosPaginaPermitidos.Contains(filtro.PageSize))
        {
            filtro.PageSize = 10;
        }

        filtro.Page = Math.Max(filtro.Page, 1);

        return View(new ActivosIndexViewModel
        {
            Resultado = await _activos.BuscarAsync(filtro, cancellationToken),
            Filtro = filtro
        });
    }

    [HttpGet]
    [RequierePermiso(PermisosSistema.ActivosCrear)]
    public async Task<IActionResult> Crear(CancellationToken cancellationToken)
    {
        var (codigo, codigoInventario) = await _activos.ObtenerSiguienteCodigoAsync(cancellationToken);

        var activo = new ActivoFormDto
        {
            Codigo = codigo,
            CodigoInventario = codigoInventario
        };

        return View(await CrearModeloAsync(activo, esEdicion: false, cancellationToken));
    }

    [HttpPost]
    [RequierePermiso(PermisosSistema.ActivosCrear)]
    [RequestSizeLimit(ArchivoImagenService.TamanoMaximoActivoBytes * 7 + ArchivoImagenService.TamanoMaximoFacturaBytes)]
    public async Task<IActionResult> Crear(
        ActivoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        // La ruta del PDF no se acepta desde el formulario: al crear solo
        // puede venir de una subida.
        modelo.Activo.FacturaPdfPath = null;

        await ValidarActivoAsync(modelo, imagenesExistentes: [], esEdicion: false, cancellationToken);

        if (!ModelState.IsValid)
        {
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: false, cancellationToken));
        }

        var configuracion = await _configuracion.ObtenerAsync(cancellationToken);
        var (guardado, rutas) = await GuardarImagenesAsync(modelo, configuracion.ImagenesPath, cancellationToken);

        if (!guardado.Exito)
        {
            ModelState.AddModelError(
                nameof(modelo.Imagenes),
                guardado.Mensaje ?? "No se pudieron guardar las imágenes del activo.");
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: false, cancellationToken));
        }

        var (guardadaFactura, rutaFactura) = await GuardarFacturaAsync(
            modelo,
            configuracion.ImagenesPath,
            cancellationToken);

        if (!guardadaFactura.Exito)
        {
            _archivos.EliminarImagenesActivo(configuracion.ImagenesPath, rutas);
            ModelState.AddModelError(
                nameof(modelo.FacturaPdf),
                guardadaFactura.Mensaje ?? "No se pudo guardar la factura del activo.");
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: false, cancellationToken));
        }

        var resultado = await _activos.CrearAsync(modelo.Activo, rutas, rutaFactura, cancellationToken);

        if (!resultado.Exito)
        {
            _archivos.EliminarImagenesActivo(configuracion.ImagenesPath, rutas);
            _archivos.EliminarFacturaActivo(configuracion.ImagenesPath, rutaFactura);
            ModelState.AddModelError(string.Empty, resultado.Mensaje ?? "No se pudo guardar el activo.");
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: false, cancellationToken));
        }

        TempData["Info"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequierePermiso(PermisosSistema.ActivosEditar)]
    public async Task<IActionResult> Editar(string codigo, CancellationToken cancellationToken)
    {
        var activo = await _activos.ObtenerAsync(codigo ?? string.Empty, cancellationToken);

        if (activo is null)
        {
            TempData["Error"] = "El activo solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        var imagenes = await _activos.ObtenerImagenesAsync(activo.Codigo, cancellationToken);

        return View(await CrearModeloAsync(activo, esEdicion: true, cancellationToken, imagenes));
    }

    [HttpPost]
    [RequierePermiso(PermisosSistema.ActivosEditar)]
    [RequestSizeLimit(ArchivoImagenService.TamanoMaximoActivoBytes * 7 + ArchivoImagenService.TamanoMaximoFacturaBytes)]
    public async Task<IActionResult> Editar(
        string codigo,
        ActivoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        var existente = await _activos.ObtenerAsync(codigo ?? string.Empty, cancellationToken);

        if (existente is null)
        {
            TempData["Error"] = "El activo solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        // El código no se modifica: se toma de la ruta para que las imágenes guardadas
        // sigan correspondiendo al activo original.
        modelo.Activo.Codigo = existente.Codigo;

        // La ruta del PDF también sale de la base, nunca del formulario.
        modelo.Activo.FacturaPdfPath = existente.FacturaPdfPath;

        var imagenesExistentes = await _activos.ObtenerImagenesAsync(existente.Codigo, cancellationToken);
        var imagenesQuitar = ImagenesQuitarValidas(modelo, imagenesExistentes);

        await ValidarActivoAsync(modelo, imagenesExistentes, esEdicion: true, cancellationToken);

        if (!ModelState.IsValid)
        {
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: true, cancellationToken, imagenesExistentes));
        }

        var configuracion = await _configuracion.ObtenerAsync(cancellationToken);
        var (guardado, rutas) = await GuardarImagenesAsync(modelo, configuracion.ImagenesPath, cancellationToken);

        if (!guardado.Exito)
        {
            ModelState.AddModelError(
                nameof(modelo.Imagenes),
                guardado.Mensaje ?? "No se pudieron guardar las imágenes del activo.");
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: true, cancellationToken, imagenesExistentes));
        }

        // Un solo PDF por activo: si se sube uno nuevo se reemplaza; si no,
        // se conserva el actual salvo que el formulario pida quitarlo.
        var (guardadaFactura, rutaFacturaNueva) = await GuardarFacturaAsync(
            modelo,
            configuracion.ImagenesPath,
            cancellationToken);

        if (!guardadaFactura.Exito)
        {
            _archivos.EliminarImagenesActivo(configuracion.ImagenesPath, rutas);
            ModelState.AddModelError(
                nameof(modelo.FacturaPdf),
                guardadaFactura.Mensaje ?? "No se pudo guardar la factura del activo.");
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: true, cancellationToken, imagenesExistentes));
        }

        var rutaFacturaAnterior = existente.FacturaPdfPath;
        var rutaFacturaFinal = rutaFacturaNueva
            ?? (modelo.FacturaPdfQuitar ? null : rutaFacturaAnterior);

        var resultado = await _activos.ActualizarAsync(
            modelo.Activo,
            rutas,
            imagenesQuitar,
            rutaFacturaFinal,
            cancellationToken);

        if (!resultado.Exito)
        {
            _archivos.EliminarImagenesActivo(configuracion.ImagenesPath, rutas);
            _archivos.EliminarFacturaActivo(configuracion.ImagenesPath, rutaFacturaNueva);
            ModelState.AddModelError(string.Empty, resultado.Mensaje ?? "No se pudieron guardar los cambios.");
            return View(await CrearModeloAsync(modelo.Activo, esEdicion: true, cancellationToken, imagenesExistentes));
        }

        // Las imágenes marcadas ya no están en la base: se borran de disco.
        if (imagenesQuitar.Count > 0)
        {
            _archivos.EliminarImagenesActivo(configuracion.ImagenesPath, imagenesQuitar);
        }

        // La factura anterior deja de existir si se reemplazó o se quitó.
        if (!string.IsNullOrWhiteSpace(rutaFacturaAnterior)
            && !string.Equals(rutaFacturaAnterior, rutaFacturaFinal, StringComparison.Ordinal))
        {
            _archivos.EliminarFacturaActivo(configuracion.ImagenesPath, rutaFacturaAnterior);
        }

        TempData["Info"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Vista detalle del activo: resumen de sus datos y su historial de depreciación.
    /// Requiere además el permiso del módulo de configuración porque muestra datos
    /// de depreciación.
    /// </summary>
    [HttpGet]
    [RequierePermiso(PermisosSistema.ConfiguracionVer)]
    public async Task<IActionResult> Detalle(
        string codigo,
        int page,
        CancellationToken cancellationToken)
    {
        var detalle = await _detalleHandler.HandleAsync(
            new DetalleActivoQuery(codigo ?? string.Empty, page),
            cancellationToken);

        if (detalle is null)
        {
            TempData["Error"] = "El activo solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        var cuentaDepartamento = await _activos.ObtenerCuentaDepartamentoAsync(
            detalle.Activo.CentroCostosDepartamento,
            cancellationToken);

        return View(new ActivoDetalleViewModel
        {
            Activo = detalle.Activo,
            Imagenes = detalle.Imagenes,
            Historial = detalle.Historial,
            CuentaDepartamento = cuentaDepartamento
        });
    }

    /// <summary>
    /// Reporte imprimible de la ficha técnica del activo: los mismos datos
    /// que la hoja de impresión de «Editar», en una página limpia con el
    /// layout de impresión (patrón de los reportes de depreciación). Solo
    /// muestra datos del activo, por lo que basta el permiso de consulta.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Reporte(string codigo, CancellationToken cancellationToken)
    {
        var activo = await _activos.ObtenerAsync(codigo ?? string.Empty, cancellationToken);

        if (activo is null)
        {
            TempData["Error"] = "El activo solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        var imagenes = await _activos.ObtenerImagenesAsync(activo.Codigo, cancellationToken);

        var cuentaDepartamento = await _activos.ObtenerCuentaDepartamentoAsync(
            activo.CentroCostosDepartamento,
            cancellationToken);

        return View(new ActivoReporteViewModel
        {
            Activo = activo,
            Imagenes = imagenes,
            CuentaDepartamento = cuentaDepartamento
        });
    }

    [HttpGet]
    public IActionResult CodigoBarra(string? codigo)
    {
        var svg = _codigoBarra.GenerarSvg(codigo);

        if (svg is null)
        {
            return BadRequest();
        }

        Response.Headers["Cache-Control"] = "no-store";
        return Content(svg, "image/svg+xml");
    }

    /// <summary>Sirve una imagen del activo desde la carpeta de imágenes configurada.</summary>
    [HttpGet]
    public async Task<IActionResult> Imagen(string ruta, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ruta) || ruta.Contains("..", StringComparison.Ordinal))
        {
            return BadRequest();
        }

        var configuracion = await _configuracion.ObtenerAsync(cancellationToken);

        if (!IntentarResolverImagen(configuracion.ImagenesPath, ruta, out var rutaCompleta)
            || !System.IO.File.Exists(rutaCompleta))
        {
            return NotFound();
        }

        var contentType = Path.GetExtension(rutaCompleta).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        return PhysicalFile(rutaCompleta, contentType);
    }

    /// <summary>Sirve el PDF de la factura del activo desde la carpeta configurada.</summary>
    [HttpGet]
    public async Task<IActionResult> Factura(string ruta, CancellationToken cancellationToken)
    {
        var normalizada = (ruta ?? string.Empty).Replace('\\', '/').TrimStart('~', '/');

        // Solo la subcarpeta «facturas» y solo PDF: la misma validación de
        // ruta que la acción Imagen impide salirse de la carpeta configurada.
        if (!normalizada.StartsWith("facturas/", StringComparison.OrdinalIgnoreCase)
            || !Path.GetExtension(normalizada).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest();
        }

        var configuracion = await _configuracion.ObtenerAsync(cancellationToken);

        if (!IntentarResolverImagen(configuracion.ImagenesPath, normalizada, out var rutaCompleta)
            || !System.IO.File.Exists(rutaCompleta))
        {
            return NotFound();
        }

        return PhysicalFile(rutaCompleta, "application/pdf", enableRangeProcessing: true);
    }

    private async Task ValidarActivoAsync(
        ActivoFormViewModel modelo,
        IReadOnlyList<string> imagenesExistentes,
        bool esEdicion,
        CancellationToken cancellationToken)
    {
        await this.ValidarAsync(_activoValidator, modelo.Activo, cancellationToken);

        var imagenes = modelo.Imagenes ?? [];
        var nuevas = imagenes.Count;
        var quitar = ImagenesQuitarValidas(modelo, imagenesExistentes);
        var restantes = imagenesExistentes.Count - quitar.Count + nuevas;

        // Al crear se exige al menos una imagen; al editar es opcional, tanto
        // para guardar sin imágenes como para quitar las que ya tiene.
        if (!esEdicion && nuevas == 0)
        {
            ModelState.AddModelError(
                nameof(modelo.Imagenes),
                "Debe subir al menos una imagen (máximo 5).");

            return;
        }

        if (restantes > 5)
        {
            ModelState.AddModelError(
                nameof(modelo.Imagenes),
                "Puede subir hasta 5 imágenes.");

            return;
        }

        for (var indice = 0; indice < nuevas; indice++)
        {
            var validacionImagen = _archivos.ValidarImagenActivo(imagenes[indice]);

            if (!validacionImagen.Exito)
            {
                ModelState.AddModelError(
                    nameof(modelo.Imagenes),
                    $"Imagen {indice + 1}: {validacionImagen.Mensaje ?? "La imagen no es válida."}");
            }
        }

        // El PDF de la factura es opcional: solo se valida si viene archivo.
        if (modelo.FacturaPdf is { Length: > 0 })
        {
            var validacionFactura = _archivos.ValidarFactura(modelo.FacturaPdf);

            if (!validacionFactura.Exito)
            {
                ModelState.AddModelError(
                    nameof(modelo.FacturaPdf),
                    validacionFactura.Mensaje ?? "El PDF de la factura no es válido.");
            }
        }
    }

    private async Task<(ResultadoOperacion Resultado, IReadOnlyList<string> Rutas)> GuardarImagenesAsync(
        ActivoFormViewModel modelo,
        string carpetaBase,
        CancellationToken cancellationToken)
    {
        if (modelo.Imagenes is null || modelo.Imagenes.Count == 0)
        {
            return (ResultadoOperacion.Ok(), []);
        }

        return await _archivos.GuardarActivoImagenesAsync(
            modelo.Imagenes,
            carpetaBase,
            modelo.Activo.Codigo,
            cancellationToken);
    }

    /// <summary>
    /// Rutas marcadas con «Quitar» que realmente pertenecen al activo: cualquier
    /// otra que llegue en la petición se ignora, para que un formulario
    /// manipulado no pueda borrar archivos de otro activo.
    /// </summary>
    private static List<string> ImagenesQuitarValidas(
        ActivoFormViewModel modelo,
        IReadOnlyList<string> imagenesExistentes)
    {
        if (modelo.ImagenesQuitar.Count == 0)
        {
            return [];
        }

        return modelo.ImagenesQuitar
            .Where(ruta => imagenesExistentes.Contains(ruta, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Guarda el PDF de la factura del formulario. Sin archivo devuelve ruta
    /// nula, que el controlador interpreta como «conservar el actual» o
    /// «sin factura» según el caso.
    /// </summary>
    private async Task<(ResultadoOperacion Resultado, string? Ruta)> GuardarFacturaAsync(
        ActivoFormViewModel modelo,
        string carpetaBase,
        CancellationToken cancellationToken)
    {
        if (modelo.FacturaPdf is null || modelo.FacturaPdf.Length == 0)
        {
            return (ResultadoOperacion.Ok(), null);
        }

        return await _archivos.GuardarFacturaActivoAsync(
            modelo.FacturaPdf,
            carpetaBase,
            modelo.Activo.Codigo,
            cancellationToken);
    }

    private static bool IntentarResolverImagen(string carpetaBase, string ruta, out string rutaCompleta)
    {
        rutaCompleta = string.Empty;

        try
        {
            var baseCompleta = Path.GetFullPath(carpetaBase);
            var normalizada = ruta.Replace('\\', '/').TrimStart('~', '/');
            var candidata = Path.GetFullPath(Path.Combine(
                baseCompleta,
                normalizada.Replace('/', Path.DirectorySeparatorChar)));

            if (!candidata.StartsWith(
                    baseCompleta + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            rutaCompleta = candidata;
            return true;
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException or IOException)
        {
            return false;
        }
    }

    private async Task<ActivoFormViewModel> CrearModeloAsync(
        ActivoFormDto activo,
        bool esEdicion,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? imagenesExistentes = null)
    {
        var catalogos = await _activos.ObtenerCatalogosAsync(cancellationToken);

        return new ActivoFormViewModel
        {
            Activo = activo,
            EsEdicion = esEdicion,
            ImagenesExistentes = imagenesExistentes ?? [],
            CentrosCostos = catalogos.Departamentos,
            CuentasDepartamentos = catalogos.CuentasDepartamentos,
            Marcas = catalogos.Marcas,
            Estados = catalogos.Estados,
            Lineas = catalogos.Lineas,
            Tipos = DatosEjemploActivos.Tipos,
            Responsables = DatosEjemploActivos.Responsables,
            Proveedores = catalogos.Proveedores
        };
    }
}
