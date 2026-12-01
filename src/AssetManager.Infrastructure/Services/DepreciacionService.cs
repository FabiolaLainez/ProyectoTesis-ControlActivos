using System.Linq.Expressions;
using AssetManager.Application.Calculos;
using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Depreciacion;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Infrastructure.Services;

public sealed class DepreciacionService : IDepreciacionService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    /// <summary>
    /// Mensaje de la regla de negocio: cada activo tiene un solo cálculo de
    /// depreciación guardado.
    /// </summary>
    private const string MensajeDuplicado =
        "Este activo ya tiene un cálculo de depreciación. Edítelo desde su historial.";

    public DepreciacionService(
        ApplicationDbContext dbContext,
        ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<ResultadoOperacion> CrearAsync(
        DepreciacionFormDto dto,
        CancellationToken cancellationToken = default)
    {
        var codigo = dto.CodigoActivo?.Trim() ?? string.Empty;

        if (await YaTieneCalculoAsync(codigo, excludeId: null, cancellationToken))
        {
            return ResultadoOperacion.Error(MensajeDuplicado);
        }

        var registro = new Depreciacion
        {
            FechaRegistro = DateTime.UtcNow,
            RegistradoPor = _currentUser.Nombre
        };

        var error = IntentarCopiar(registro, dto, codigo);

        if (error is not null)
        {
            return ResultadoOperacion.Error(error);
        }

        _dbContext.Depreciaciones.Add(registro);

        if (!await GuardarAsync(cancellationToken))
        {
            return ResultadoOperacion.Error("No se pudo guardar el cálculo de depreciación.");
        }

        return ResultadoOperacion.Ok(
            $"La depreciación del activo {codigo} se guardó correctamente.");
    }

    public async Task<ResultadoOperacion> ActualizarAsync(
        int id,
        DepreciacionFormDto dto,
        CancellationToken cancellationToken = default)
    {
        var registro = await _dbContext.Depreciaciones
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (registro is null)
        {
            return ResultadoOperacion.Error("El cálculo de depreciación solicitado no existe.");
        }

        var codigo = dto.CodigoActivo?.Trim() ?? string.Empty;

        // El propio cálculo no cuenta como duplicado: al editar solo se
        // valida que ningún otro registro use el mismo activo.
        if (await YaTieneCalculoAsync(codigo, excludeId: id, cancellationToken))
        {
            return ResultadoOperacion.Error(MensajeDuplicado);
        }

        // FechaRegistro y RegistradoPor conservan la alta original: la edición
        // queda asentada en la auditoría.
        var error = IntentarCopiar(registro, dto, codigo);

        if (error is not null)
        {
            return ResultadoOperacion.Error(error);
        }

        if (!await GuardarAsync(cancellationToken))
        {
            return ResultadoOperacion.Error("No se pudo actualizar el cálculo de depreciación.");
        }

        return ResultadoOperacion.Ok(
            $"La depreciación del activo {codigo} se actualizó correctamente.");
    }

    public async Task<ResultadoOperacion> EliminarAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var registro = await _dbContext.Depreciaciones
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (registro is null)
        {
            return ResultadoOperacion.Error("El cálculo de depreciación solicitado no existe.");
        }

        var codigo = registro.CodigoActivo;
        _dbContext.Depreciaciones.Remove(registro);

        if (!await GuardarAsync(cancellationToken))
        {
            return ResultadoOperacion.Error("No se pudo eliminar el cálculo de depreciación.");
        }

        return ResultadoOperacion.Ok(
            $"La depreciación del activo {codigo} se eliminó correctamente.");
    }

    public async Task<DepreciacionListadoDto?> ObtenerPorIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var registro = await _dbContext.Depreciaciones
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (registro is null)
        {
            return null;
        }

        var activo = await _dbContext.Activos
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Codigo == registro.CodigoActivo, cancellationToken);

        return new DepreciacionListadoDto
        {
            Id = registro.Id,
            CodigoActivo = registro.CodigoActivo,
            DescripcionActivo = registro.DescripcionActivo,
            CodigoInventarioActivo = activo?.CodigoInventario,
            ModeloActivo = activo?.Modelo,
            SerieActivo = activo?.Serie,
            FechaRegistro = registro.FechaRegistro,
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
            MetodoDepreciacion = registro.MetodoDepreciacion,
            RegistradoPor = registro.RegistradoPor
        };
    }

    public async Task<PagedResult<DepreciacionListadoDto>> BuscarHistorialAsync(
        string codigoActivo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizado = codigoActivo?.Trim() ?? string.Empty;
        var pagina = Math.Max(page, 1);
        var tamanoPagina = pageSize > 0 ? pageSize : 10;

        if (string.IsNullOrEmpty(normalizado))
        {
            return PagedResult<DepreciacionListadoDto>.Vacio(pagina, tamanoPagina);
        }

        var consulta = _dbContext.Depreciaciones
            .AsNoTracking()
            .Where(d => d.CodigoActivo.ToLower() == normalizado.ToLower());

        var total = await consulta.CountAsync(cancellationToken);

        var items = await consulta
            .OrderByDescending(d => d.FechaRegistro)
            .ThenByDescending(d => d.Id)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(ProyeccionListado)
            .ToListAsync(cancellationToken);

        return new PagedResult<DepreciacionListadoDto>(items, pagina, tamanoPagina, total);
    }

    public async Task<PagedResult<DepreciacionListadoDto>> ListarAsync(
        string? busqueda,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var pagina = Math.Max(page, 1);
        var tamanoPagina = pageSize > 0 ? pageSize : 10;
        var termino = busqueda?.Trim().ToLowerInvariant();

        IQueryable<Depreciacion> consulta = _dbContext.Depreciaciones.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(termino))
        {
            // Mismo criterio que el listado de activos (código, inventario,
            // equipo, modelo, serie, marca y departamento), más el código y la
            // descripción guardados en el propio cálculo.
            consulta = consulta.Where(d =>
                d.CodigoActivo.ToLower().Contains(termino)
                || (d.DescripcionActivo != null && d.DescripcionActivo.ToLower().Contains(termino))
                || _dbContext.Activos.Any(a =>
                    a.Codigo == d.CodigoActivo
                    && (a.CodigoInventario.ToLower().Contains(termino)
                        || a.DescripcionEquipo.ToLower().Contains(termino)
                        || (a.Modelo != null && a.Modelo.ToLower().Contains(termino))
                        || (a.Serie != null && a.Serie.ToLower().Contains(termino))
                        || a.Marca.ToLower().Contains(termino)
                        || a.CentroCostosDepartamento.ToLower().Contains(termino))));
        }

        var total = await consulta.CountAsync(cancellationToken);

        var items = await consulta
            .OrderByDescending(d => d.FechaRegistro)
            .ThenByDescending(d => d.Id)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(ProyeccionListado)
            .ToListAsync(cancellationToken);

        // El cálculo guarda una copia de la descripción, pero no el inventario,
        // modelo ni serie: esos datos se completan con el catálogo de activos
        // para que la ficha del reporte general los muestre.
        await CompletarDatosDelActivoAsync(items, cancellationToken);

        return new PagedResult<DepreciacionListadoDto>(items, pagina, tamanoPagina, total);
    }

    /// <summary>Fila del listado/reporte tal como se guarda el cálculo.</summary>
    private static readonly Expression<Func<Depreciacion, DepreciacionListadoDto>> ProyeccionListado =
        d => new DepreciacionListadoDto
        {
            Id = d.Id,
            CodigoActivo = d.CodigoActivo,
            DescripcionActivo = d.DescripcionActivo,
            FechaRegistro = d.FechaRegistro,
            FechaAdquisicion = d.FechaAdquisicion,
            ValorAdquisicion = d.ValorAdquisicion,
            ValorResidual = d.ValorResidual,
            FechaInicioDepreciacion = d.FechaInicioDepreciacion,
            FechaFinalDepreciacion = d.FechaFinalDepreciacion,
            TasaDepreciacion = d.TasaDepreciacion,
            PorcentajeResidual = d.PorcentajeResidual,
            AniosVidaUtil = d.AniosVidaUtil,
            ValorDepreciacionAnual = d.ValorDepreciacionAnual,
            NumeroCompra = d.NumeroCompra,
            NombreProveedor = d.NombreProveedor,
            MetodoDepreciacion = d.MetodoDepreciacion,
            RegistradoPor = d.RegistradoPor
        };

    private static string? IntentarCopiar(Depreciacion registro, DepreciacionFormDto dto, string codigo)
    {
        if (string.IsNullOrEmpty(codigo))
        {
            return "Seleccione un activo.";
        }

        if (dto.ValorAdquisicion is not { } valorAdquisicion)
        {
            return "El valor de adquisición es obligatorio.";
        }

        if (dto.FechaInicioDepreciacion is not { } fechaInicio)
        {
            return "La fecha de inicio de depreciación es obligatoria.";
        }

        if (dto.FechaFinalDepreciacion is null)
        {
            return "La fecha final de depreciación es obligatoria.";
        }

        if (dto.AniosVidaUtil is not { } anios)
        {
            return "Los años de vida útil son obligatorios.";
        }

        registro.CodigoActivo = codigo;
        registro.DescripcionActivo = Normalizar(dto.DescripcionActivo);
        registro.FechaAdquisicion = dto.FechaAdquisicion;
        registro.ValorAdquisicion = valorAdquisicion;

        // El residual no se captura: sale del porcentaje (Recalcular lo puso en
        // el DTO). Si faltara el costo se conserva el valor guardado.
        registro.ValorResidual = dto.ValorResidual ?? registro.ValorResidual;
        registro.FechaInicioDepreciacion = fechaInicio;
        registro.FechaFinalDepreciacion = dto.FechaFinalDepreciacion;
        registro.TasaDepreciacion = dto.TasaDepreciacion;
        registro.PorcentajeResidual = dto.PorcentajeResidual;
        registro.AniosVidaUtil = anios;
        registro.ValorDepreciacionAnual = dto.ValorDepreciacionAnual;
        registro.NumeroCompra = Normalizar(dto.NumeroCompra);
        registro.NombreProveedor = Normalizar(dto.NombreProveedor);
        registro.MetodoDepreciacion = dto.MetodoDepreciacion.Trim();

        // La depreciación mensual se eliminó: el tipo siempre es Anual.
        registro.TipoDepreciacion = DepreciacionCalculadora.TipoAnual;

        return null;
    }

    /// <summary>
    /// Indica si el activo ya tiene un cálculo guardado. Al editar se excluye
    /// el propio registro para que no se marque como duplicado de sí mismo.
    /// </summary>
    private async Task<bool> YaTieneCalculoAsync(
        string codigoActivo,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        var normalizado = codigoActivo.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(normalizado))
        {
            return false;
        }

        var consulta = _dbContext.Depreciaciones
            .AsNoTracking()
            .Where(d => d.CodigoActivo.ToLower() == normalizado);

        if (excludeId.HasValue)
        {
            consulta = consulta.Where(d => d.Id != excludeId.Value);
        }

        return await consulta.AnyAsync(cancellationToken);
    }

    /// <summary>
    /// Rellena inventario, modelo y serie de los cálculos con una única
    /// consulta al catálogo de activos (nunca por fila, para evitar N+1).
    /// </summary>
    private async Task CompletarDatosDelActivoAsync(
        IReadOnlyList<DepreciacionListadoDto> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return;
        }

        var codigos = items
            .Select(item => item.CodigoActivo)
            .Distinct()
            .ToList();

        var activos = await _dbContext.Activos
            .AsNoTracking()
            .Where(a => codigos.Contains(a.Codigo))
            .Select(a => new { a.Codigo, a.CodigoInventario, a.Modelo, a.Serie })
            .ToListAsync(cancellationToken);

        if (activos.Count == 0)
        {
            return;
        }

        var porCodigo = activos.ToDictionary(a => a.Codigo, StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            if (porCodigo.TryGetValue(item.CodigoActivo, out var activo))
            {
                item.CodigoInventarioActivo = activo.CodigoInventario;
                item.ModeloActivo = activo.Modelo;
                item.SerieActivo = activo.Serie;
            }
        }
    }

    private async Task<bool> GuardarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
