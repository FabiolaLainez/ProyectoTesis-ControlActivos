using System.Security.Claims;
using AssetManager.Application.Calculos;
using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Dtos.Depreciacion;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Extensions;
using AssetManager.Web.Models;
using AssetManager.Web.Security;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

/// <summary>
/// Cálculo de depreciación de activos fijos con CRUD completo. La pantalla
/// principal lista los equipos del catálogo (igual que el módulo de activos) y
/// de cada uno se abre su formulario de cálculo o su historial de cálculos.
/// </summary>
[RequierePermiso(PermisosSistema.ConfiguracionVer)]
public sealed class DepreciacionController : Controller
{
    private const int TamanoPaginaHistorial = 10;

    private static readonly HashSet<int> TamanosPaginaPermitidos = [10, 20, 50];

    private readonly IActivoService _activos;
    private readonly IDepreciacionService _depreciaciones;
    private readonly IPermisoService _permisos;
    private readonly IValidator<DepreciacionFormDto> _depreciacionValidator;

    public DepreciacionController(
        IActivoService activos,
        IDepreciacionService depreciaciones,
        IPermisoService permisos,
        IValidator<DepreciacionFormDto> depreciacionValidator)
    {
        _activos = activos;
        _depreciaciones = depreciaciones;
        _permisos = permisos;
        _depreciacionValidator = depreciacionValidator;
    }

    /// <summary>
    /// Sin código ni "nueva" lista los equipos del catálogo; con "nueva" abre un
    /// formulario vacío para elegir el equipo, y con código abre el formulario
    /// de ese equipo (desde su fila o desde la ficha del activo).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        ActivoFiltro filtro,
        string? codigo,
        bool nueva,
        CancellationToken cancellationToken)
    {
        // Mismos tamaños de página permitidos que el listado de activos.
        if (!TamanosPaginaPermitidos.Contains(filtro.PageSize))
        {
            filtro.PageSize = 10;
        }

        filtro.Page = Math.Max(filtro.Page, 1);

        var modelo = new DepreciacionViewModel { Filtro = filtro };

        // Sin el permiso de edición solo se consulta el listado: el formulario
        // de cálculo no se abre para perfiles de solo lectura (rol Consulta).
        if (!await PuedeEditarAsync(cancellationToken))
        {
            nueva = false;
            codigo = null;
        }

        if (!nueva && string.IsNullOrWhiteSpace(codigo))
        {
            modelo.Equipos = await _activos.BuscarAsync(filtro, cancellationToken);
            return View(modelo);
        }

        modelo.MostrarFormulario = true;
        modelo.Activos = await _activos.ListarAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(codigo))
        {
            return View(modelo);
        }

        var activo = await _activos.ObtenerAsync(codigo, cancellationToken);

        if (activo is null)
        {
            TempData["Error"] = "El equipo solicitado no existe en el catálogo.";
            return RedirectToAction(nameof(Index));
        }

        modelo.Depreciacion = new DepreciacionFormDto
        {
            CodigoActivo = activo.Codigo,
            DescripcionActivo = activo.DescripcionEquipo
        };

        return View(modelo);
    }

    [HttpPost]
    [RequierePermiso(PermisosSistema.ConfiguracionEditar)]
    public async Task<IActionResult> Index(
        DepreciacionViewModel modelo,
        CancellationToken cancellationToken)
    {
        // Si la validación falla, la vista se vuelve a dibujar con el formulario
        // visible para que el usuario corrija lo que envió.
        modelo.MostrarFormulario = true;

        // El desplegable de equipos solo existe en el alta: la edición muestra
        // el equipo como dato de solo lectura.
        if (!modelo.IdEdicion.HasValue)
        {
            modelo.Activos = await _activos.ListarAsync(cancellationToken);
        }

        var activo = string.IsNullOrWhiteSpace(modelo.Depreciacion.CodigoActivo)
            ? null
            : await _activos.ObtenerAsync(modelo.Depreciacion.CodigoActivo, cancellationToken);

        if (activo is null)
        {
            ModelState.AddModelError(
                $"Depreciacion.{nameof(DepreciacionFormDto.CodigoActivo)}",
                "El activo seleccionado no existe en el catálogo.");
        }
        else
        {
            // La descripción es de solo lectura: se toma del activo y no del
            // formulario. Las fechas y los valores se capturan manualmente.
            modelo.Depreciacion.DescripcionActivo = activo.DescripcionEquipo;
            LimpiarEstadoCamposDeActivo();
        }

        Recalcular(modelo.Depreciacion);
        LimpiarEstadoCamposCalculados();

        await this.ValidarAsync(_depreciacionValidator, modelo.Depreciacion, cancellationToken);

        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        // Un IdEdicion indica que se está actualizando un cálculo existente.
        var resultado = modelo.IdEdicion.HasValue
            ? await _depreciaciones.ActualizarAsync(
                modelo.IdEdicion.Value,
                modelo.Depreciacion,
                cancellationToken)
            : await _depreciaciones.CrearAsync(modelo.Depreciacion, cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Mensaje ?? "No se pudo guardar el cálculo de depreciación.");

            return View(modelo);
        }

        TempData["Info"] = resultado.Mensaje;

        // Se vuelve al historial del equipo para ver el cálculo recién guardado.
        return RedirectToAction(nameof(Historial), new { codigo = modelo.Depreciacion.CodigoActivo });
    }

    /// <summary>Cálculos guardados de un equipo, con sus acciones de CRUD.</summary>
    [HttpGet]
    public async Task<IActionResult> Historial(
        string codigo,
        int page,
        CancellationToken cancellationToken)
    {
        var activo = await _activos.ObtenerAsync(codigo ?? string.Empty, cancellationToken);

        if (activo is null)
        {
            TempData["Error"] = "El equipo solicitado no existe en el catálogo.";
            return RedirectToAction(nameof(Index));
        }

        var historial = await _depreciaciones.BuscarHistorialAsync(
            activo.Codigo,
            page,
            TamanoPaginaHistorial,
            cancellationToken);

        return View(new DepreciacionViewModel
        {
            Depreciacion = new DepreciacionFormDto
            {
                CodigoActivo = activo.Codigo,
                DescripcionActivo = activo.DescripcionEquipo
            },
            Historial = historial
        });
    }

    /// <summary>
    /// Reporte imprimible de depreciación. Con "id" imprime ese cálculo en
    /// particular; sin "id" y con código imprime el cálculo más reciente del
    /// equipo, o el resumen general de su depreciación cuando se pasa
    /// "historial". Sin código muestra todos los cálculos que cumplan los
    /// filtros del listado.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Reporte(
        string? codigo,
        int? id,
        bool historial,
        ActivoFiltro filtro,
        CancellationToken cancellationToken)
    {
        // Un identificador fija el cálculo que se va a imprimir: el activo se
        // toma del propio registro, de modo que la URL funciona aunque no
        // traiga el código.
        if (id.HasValue)
        {
            var registro = await _depreciaciones.ObtenerPorIdAsync(id.Value, cancellationToken);

            if (registro is null
                || (!string.IsNullOrWhiteSpace(codigo)
                    && !string.Equals(
                        registro.CodigoActivo,
                        codigo.Trim(),
                        StringComparison.OrdinalIgnoreCase)))
            {
                TempData["Error"] = "El cálculo de depreciación solicitado no existe.";
                return RedirigirAlHistorial(codigo);
            }

            var activoDelRegistro = await _activos.ObtenerAsync(
                registro.CodigoActivo,
                cancellationToken);

            if (activoDelRegistro is null)
            {
                TempData["Error"] = "El equipo solicitado no existe en el catálogo.";
                return RedirectToAction(nameof(Index));
            }

            return View(CrearReporteDelEquipo(
                activoDelRegistro,
                new PagedResult<DepreciacionListadoDto>([registro], Page: 1, PageSize: 1, TotalCount: 1)));
        }

        if (!string.IsNullOrWhiteSpace(codigo))
        {
            var activo = await _activos.ObtenerAsync(codigo, cancellationToken);

            if (activo is null)
            {
                TempData["Error"] = "El equipo solicitado no existe en el catálogo.";
                return RedirectToAction(nameof(Index));
            }

            // Sin "historial" la ficha lleva un solo cálculo: el más reciente.
            // Con "historial" se imprime el resumen general de la depreciación.
            var calculos = await _depreciaciones.BuscarHistorialAsync(
                activo.Codigo,
                page: 1,
                pageSize: historial ? int.MaxValue : 1,
                cancellationToken);

            return View(CrearReporteDelEquipo(activo, calculos, resumen: historial));
        }

        // Reporte general: entran todos los cálculos que cumplan el filtro.
        return View(new ReporteViewModel
        {
            Historial = await _depreciaciones.ListarAsync(
                filtro.Busqueda,
                page: 1,
                pageSize: int.MaxValue,
                cancellationToken)
        });
    }

    /// <summary>Carga un cálculo guardado en el formulario para editarlo.</summary>
    [HttpGet]
    [RequierePermiso(PermisosSistema.ConfiguracionEditar)]
    public async Task<IActionResult> Editar(int id, CancellationToken cancellationToken)
    {
        var registro = await _depreciaciones.ObtenerPorIdAsync(id, cancellationToken);

        if (registro is null)
        {
            TempData["Error"] = "El cálculo de depreciación solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        return View(nameof(Index), new DepreciacionViewModel
        {
            Depreciacion = MapearFormulario(registro),
            IdEdicion = id,
            MostrarFormulario = true
        });
    }

    /// <summary>Ficha de solo lectura de un cálculo guardado.</summary>
    [HttpGet]
    public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
    {
        var registro = await _depreciaciones.ObtenerPorIdAsync(id, cancellationToken);

        if (registro is null)
        {
            TempData["Error"] = "El cálculo de depreciación solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        return View(registro);
    }

    [HttpPost]
    [RequierePermiso(PermisosSistema.ConfiguracionEditar)]
    public async Task<IActionResult> Eliminar(
        int id,
        string codigo,
        CancellationToken cancellationToken)
    {
        var resultado = await _depreciaciones.EliminarAsync(id, cancellationToken);

        if (resultado.Exito)
        {
            TempData["Info"] = resultado.Mensaje;
        }
        else
        {
            TempData["Error"] = resultado.Mensaje ?? "No se pudo eliminar el cálculo de depreciación.";
        }

        // Se vuelve al historial del equipo afectado.
        return string.IsNullOrWhiteSpace(codigo)
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Historial), new { codigo });
    }

    /// <summary>Ficha imprimible de un equipo con sus cálculos.</summary>
    private static ReporteViewModel CrearReporteDelEquipo(
        ActivoFormDto activo,
        PagedResult<DepreciacionListadoDto> calculos,
        bool resumen = false) => new()
        {
            Activo = activo,
            Titulo = $"Historial de depreciaciones · {activo.Codigo}",
            Historial = calculos,
            Resumen = resumen
        };

    /// <summary>
    /// Vuelve al historial del equipo cuando se conoce el código; si no, al
    /// listado de la pantalla de depreciación.
    /// </summary>
    private IActionResult RedirigirAlHistorial(string? codigo) =>
        string.IsNullOrWhiteSpace(codigo)
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Historial), new { codigo });

    private static DepreciacionFormDto MapearFormulario(DepreciacionListadoDto registro) => new()
    {
        CodigoActivo = registro.CodigoActivo,
        DescripcionActivo = registro.DescripcionActivo,
        FechaAdquisicion = registro.FechaAdquisicion,
        ValorAdquisicion = registro.ValorAdquisicion,
        ValorResidual = registro.ValorResidual,
        FechaInicioDepreciacion = registro.FechaInicioDepreciacion,
        FechaFinalDepreciacion = registro.FechaFinalDepreciacion,
        TasaDepreciacion = registro.TasaDepreciacion,
        PorcentajeResidual = registro.PorcentajeResidual,
        AniosVidaUtil = registro.AniosVidaUtil,
        ValorDepreciacionAnual = registro.ValorDepreciacionAnual,
        NumeroCompra = registro.NumeroCompra,
        NombreProveedor = registro.NombreProveedor,
        MetodoDepreciacion = registro.MetodoDepreciacion
    };

    /// <summary>
    /// Recalcula en el servidor los campos derivados: la vida útil se obtiene de
    /// las fechas capturadas y la depreciación anual del costo, el residual y
    /// los años, de modo que no dependen de lo que envíe el navegador.
    /// </summary>
    private static void Recalcular(DepreciacionFormDto depreciacion)
    {
        depreciacion.AniosVidaUtil = DepreciacionCalculadora.CalcularAniosVidaUtil(
            depreciacion.FechaInicioDepreciacion,
            depreciacion.FechaFinalDepreciacion);

        // La tasa es fija y el residual sale del porcentaje capturado.
        depreciacion.TasaDepreciacion = DepreciacionCalculadora.TasaPredeterminada;

        depreciacion.ValorResidual = DepreciacionCalculadora.CalcularValorResidual(
            depreciacion.ValorAdquisicion,
            depreciacion.PorcentajeResidual);

        // Anual = (costo − residual) ÷ años.
        depreciacion.ValorDepreciacionAnual = DepreciacionCalculadora.CalcularDepreciacionAnual(
            depreciacion.ValorAdquisicion,
            depreciacion.ValorResidual,
            depreciacion.AniosVidaUtil);
    }

    private void LimpiarEstadoCamposDeActivo()
    {
        ModelState.Remove($"Depreciacion.{nameof(DepreciacionFormDto.DescripcionActivo)}");
    }

    /// <summary>
    /// Indica si el usuario en sesión puede capturar o modificar cálculos. Sin
    /// ese permiso la depreciación es de solo lectura (rol Consulta).
    /// </summary>
    private async Task<bool> PuedeEditarAsync(CancellationToken cancellationToken)
    {
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return usuarioId is not null
            && await _permisos.TienePermisoAsync(
                usuarioId,
                PermisosSistema.ConfiguracionEditar,
                cancellationToken);
    }

    /// <summary>
    /// Quita del estado de validación los campos que acaba de calcular el
    /// servidor para que la vista muestre el resultado calculado.
    /// </summary>
    private void LimpiarEstadoCamposCalculados()
    {
        ModelState.Remove($"Depreciacion.{nameof(DepreciacionFormDto.AniosVidaUtil)}");
        ModelState.Remove($"Depreciacion.{nameof(DepreciacionFormDto.ValorResidual)}");
        ModelState.Remove($"Depreciacion.{nameof(DepreciacionFormDto.ValorDepreciacionAnual)}");
    }
}
