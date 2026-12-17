using System.Globalization;
using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Infrastructure.Services;

public sealed class ActivoService : IActivoService
{
    private const string EstadoBaja = "Baja";

    private readonly ApplicationDbContext _dbContext;
    private readonly INotificacionService _notificaciones;

    public ActivoService(ApplicationDbContext dbContext, INotificacionService notificaciones)
    {
        _dbContext = dbContext;
        _notificaciones = notificaciones;
    }

    public async Task<PagedResult<ActivoListadoDto>> BuscarAsync(
        ActivoFiltro filtro,
        CancellationToken cancellationToken = default)
    {
        var pagina = Math.Max(filtro.Page, 1);
        var tamanoPagina = filtro.PageSize > 0 ? filtro.PageSize : 10;
        var termino = filtro.Busqueda?.Trim().ToLowerInvariant();

        IQueryable<Activo> consulta = _dbContext.Activos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(termino))
        {
            consulta = consulta.Where(activo =>
                activo.Codigo.ToLower().Contains(termino)
                || activo.CodigoInventario.ToLower().Contains(termino)
                || activo.DescripcionEquipo.ToLower().Contains(termino)
                || (activo.Modelo != null && activo.Modelo.ToLower().Contains(termino))
                || (activo.Serie != null && activo.Serie.ToLower().Contains(termino))
                || activo.Marca.ToLower().Contains(termino)
                || activo.CentroCostosDepartamento.ToLower().Contains(termino));
        }

        if (filtro.SoloDepreciados)
        {
            // Botón «Depreciados»: solo los equipos con al menos un cálculo.
            consulta = consulta.Where(activo =>
                _dbContext.Depreciaciones.Any(depreciacion =>
                    depreciacion.CodigoActivo == activo.Codigo));
        }

        var total = await consulta.CountAsync(cancellationToken);

        var items = await consulta
            .OrderBy(activo => activo.Codigo)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(activo => new ActivoListadoDto
            {
                Codigo = activo.Codigo,
                CodigoInventario = activo.CodigoInventario,
                DescripcionEquipo = activo.DescripcionEquipo,
                CentroCostosDepartamento = activo.CentroCostosDepartamento,
                Marca = activo.Marca,
                Estado = activo.Estado,
                Linea = activo.Linea,
                Tipo = activo.Tipo,
                Responsable = activo.Responsable
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<ActivoListadoDto>(items, pagina, tamanoPagina, total);
    }

    public async Task<ActivoFormDto?> ObtenerAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        var normalizado = codigo?.Trim() ?? string.Empty;

        var activo = await _dbContext.Activos
            .AsNoTracking()
            .FirstOrDefaultAsync(
                a => a.Codigo.ToLower() == normalizado.ToLower(),
                cancellationToken);

        return activo is null ? null : Mapear(activo);
    }

    public async Task<IReadOnlyList<ActivoFormDto>> ListarAsync(
        CancellationToken cancellationToken = default)
    {
        var activos = await _dbContext.Activos
            .AsNoTracking()
            .OrderBy(a => a.Codigo)
            .ToListAsync(cancellationToken);

        return activos.Select(Mapear).ToList();
    }

    public async Task<IReadOnlyList<string>> ObtenerImagenesAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        var normalizado = codigo?.Trim() ?? string.Empty;

        var activoId = await _dbContext.Activos
            .AsNoTracking()
            .Where(a => a.Codigo.ToLower() == normalizado.ToLower())
            .Select(a => (int?)a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (activoId is null)
        {
            return [];
        }

        return await _dbContext.ActivoImagenes
            .AsNoTracking()
            .Where(i => i.ActivoId == activoId.Value)
            .OrderBy(i => i.Orden)
            .Select(i => i.Ruta)
            .ToListAsync(cancellationToken);
    }

    public async Task<(string Codigo, string CodigoInventario)> ObtenerSiguienteCodigoAsync(
        CancellationToken cancellationToken = default)
    {
        var codigos = await _dbContext.Activos
            .AsNoTracking()
            .Select(a => a.Codigo)
            .ToListAsync(cancellationToken);

        var maximo = 0;

        foreach (var codigoExistente in codigos)
        {
            if (int.TryParse(codigoExistente, out var numero) && numero > maximo)
            {
                maximo = numero;
            }
        }

        var codigo = (maximo + 1).ToString(CultureInfo.InvariantCulture);

        return (codigo, codigo.PadLeft(5, '0'));
    }

    public async Task<CatalogosActivosDto> ObtenerCatalogosAsync(
        CancellationToken cancellationToken = default)
    {
        var estados = await _dbContext.Estados
            .AsNoTracking()
            .OrderBy(e => e.Nombre)
            .Select(e => e.Nombre)
            .ToListAsync(cancellationToken);

        var marcas = await _dbContext.Marcas
            .AsNoTracking()
            .OrderBy(m => m.Nombre)
            .Select(m => m.Nombre)
            .ToListAsync(cancellationToken);

        var lineas = await _dbContext.Lineas
            .AsNoTracking()
            .OrderBy(l => l.Nombre)
            .Select(l => l.Nombre)
            .ToListAsync(cancellationToken);

        var proveedores = await _dbContext.Proveedores
            .AsNoTracking()
            .OrderBy(p => p.Nombre)
            .Select(p => p.Nombre)
            .ToListAsync(cancellationToken);

        var departamentos = await _dbContext.Departamentos
            .AsNoTracking()
            .OrderBy(d => d.Nombre)
            .Select(d => d.Nombre)
            .ToListAsync(cancellationToken);

        var cuentasDepartamentos = await _dbContext.Departamentos
            .AsNoTracking()
            .Where(d => d.CuentaDepartamento != null)
            .ToDictionaryAsync(
                d => d.Nombre,
                d => d.CuentaDepartamento,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        return new CatalogosActivosDto
        {
            Estados = estados,
            Marcas = marcas,
            Lineas = lineas,
            Proveedores = proveedores,
            Departamentos = departamentos,
            CuentasDepartamentos = cuentasDepartamentos
        };
    }

    public async Task<string?> ObtenerCuentaDepartamentoAsync(
        string nombreDepartamento,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreDepartamento))
        {
            return null;
        }

        var nombre = nombreDepartamento.Trim();

        return await _dbContext.Departamentos
            .AsNoTracking()
            .Where(d => d.Nombre == nombre)
            .Select(d => d.CuentaDepartamento)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ResultadoOperacion> CrearAsync(
        ActivoFormDto dto,
        IReadOnlyList<string> rutasImagenes,
        string? rutaFacturaPdf,
        CancellationToken cancellationToken = default)
    {
        var duplicado = await VerificarDuplicadoAsync(dto, activoIdExcluir: null, cancellationToken);

        if (duplicado is not null)
        {
            return duplicado;
        }

        var activo = new Activo
        {
            FechaCreacion = DateTime.UtcNow,
            FechaModificacion = DateTime.UtcNow
        };

        Aplicar(activo, dto);

        // La ruta del PDF no viene del formulario: la resuelve el controlador
        // (subida o ausente) y se asigna aquí.
        activo.FacturaPdfPath = Normalizar(rutaFacturaPdf);

        var orden = 1;

        foreach (var ruta in rutasImagenes)
        {
            activo.Imagenes.Add(new ActivoImagen
            {
                Ruta = ruta,
                Orden = orden++,
                FechaRegistro = DateTime.UtcNow
            });
        }

        _dbContext.Activos.Add(activo);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Error(
                $"No se pudo guardar el activo '{dto.Codigo}': ya existe un activo con ese código o código de inventario.");
        }

        if (string.Equals(activo.Estado, EstadoBaja, StringComparison.OrdinalIgnoreCase))
        {
            await _notificaciones.RegistrarConstanciaBajaAsync(activo, cancellationToken);
        }

        return ResultadoOperacion.Ok($"El activo {activo.Codigo} se creó correctamente.");
    }

    public async Task<ResultadoOperacion> ActualizarAsync(
        ActivoFormDto dto,
        IReadOnlyList<string> rutasImagenesNuevas,
        IReadOnlyList<string> rutasImagenesQuitar,
        string? rutaFacturaPdf,
        CancellationToken cancellationToken = default)
    {
        var normalizado = dto.Codigo?.Trim() ?? string.Empty;

        var activo = await _dbContext.Activos
            .FirstOrDefaultAsync(
                a => a.Codigo.ToLower() == normalizado.ToLower(),
                cancellationToken);

        if (activo is null)
        {
            return ResultadoOperacion.Error("El activo solicitado no existe.");
        }

        var estadoAnterior = activo.Estado;

        var duplicado = await VerificarDuplicadoAsync(dto, activo.Id, cancellationToken);

        if (duplicado is not null)
        {
            return duplicado;
        }

        Aplicar(activo, dto);
        activo.FechaModificacion = DateTime.UtcNow;

        // Se asigna siempre: el controlador resuelve antes si se conserva la
        // ruta que ya estaba en la base, la recién subida o ninguna (null).
        activo.FacturaPdfPath = Normalizar(rutaFacturaPdf);

        var orden = await _dbContext.ActivoImagenes
            .Where(i => i.ActivoId == activo.Id)
            .CountAsync(cancellationToken);

        foreach (var ruta in rutasImagenesNuevas)
        {
            activo.Imagenes.Add(new ActivoImagen
            {
                Ruta = ruta,
                Orden = ++orden,
                FechaRegistro = DateTime.UtcNow
            });
        }

        // Se quitan las imágenes marcadas en el formulario. El controlador ya
        // filtró las rutas para que solo puedan ser las de este activo; el
        // orden se calculó antes, así que las nuevas no chocan con ellas.
        if (rutasImagenesQuitar.Count > 0)
        {
            var aQuitar = await _dbContext.ActivoImagenes
                .Where(i => i.ActivoId == activo.Id && rutasImagenesQuitar.Contains(i.Ruta))
                .ToListAsync(cancellationToken);

            _dbContext.ActivoImagenes.RemoveRange(aQuitar);
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Error(
                $"No se pudieron guardar los cambios del activo '{dto.Codigo}': ya existe un activo con ese código o código de inventario.");
        }

        // Al pasar a Baja se deja la constancia en Notificaciones para que el
        // historial de bajas sea consultable por código.
        if (!string.Equals(estadoAnterior, EstadoBaja, StringComparison.OrdinalIgnoreCase)
            && string.Equals(activo.Estado, EstadoBaja, StringComparison.OrdinalIgnoreCase))
        {
            await _notificaciones.RegistrarConstanciaBajaAsync(activo, cancellationToken);
        }

        return ResultadoOperacion.Ok($"Los cambios del activo {activo.Codigo} se guardaron correctamente.");
    }

    private async Task<ResultadoOperacion?> VerificarDuplicadoAsync(
        ActivoFormDto dto,
        int? activoIdExcluir,
        CancellationToken cancellationToken)
    {
        var codigo = dto.Codigo?.Trim() ?? string.Empty;
        var codigoInventario = dto.CodigoInventario?.Trim() ?? string.Empty;

        var consulta = _dbContext.Activos.AsNoTracking().AsQueryable();

        if (activoIdExcluir.HasValue)
        {
            consulta = consulta.Where(a => a.Id != activoIdExcluir.Value);
        }

        if (!string.IsNullOrEmpty(codigo)
            && await consulta.AnyAsync(
                a => a.Codigo.ToLower() == codigo.ToLower(),
                cancellationToken))
        {
            return ResultadoOperacion.Error($"Ya existe un activo con el código '{codigo}'.");
        }

        if (!string.IsNullOrEmpty(codigoInventario)
            && await consulta.AnyAsync(
                a => a.CodigoInventario.ToLower() == codigoInventario.ToLower(),
                cancellationToken))
        {
            return ResultadoOperacion.Error(
                $"Ya existe un activo con el código de inventario '{codigoInventario}'.");
        }

        return null;
    }

    private static void Aplicar(Activo activo, ActivoFormDto dto)
    {
        activo.Codigo = dto.Codigo.Trim();
        activo.CodigoInventario = dto.CodigoInventario.Trim();
        activo.DescripcionEquipo = dto.DescripcionEquipo.Trim();

        // Unidad es siempre 1: cada activo representa una sola unidad y el
        // campo no se captura ni se edita en ninguna pantalla.
        activo.Unidad = "1";

        activo.CentroCostosDepartamento = dto.CentroCostosDepartamento.Trim();
        activo.Ubicacion = dto.Ubicacion.Trim();
        activo.Modelo = Normalizar(dto.Modelo);
        activo.Serie = Normalizar(dto.Serie);
        activo.Marca = dto.Marca.Trim();
        activo.Estado = dto.Estado.Trim();
        activo.Linea = dto.Linea.Trim();
        activo.Tipo = dto.Tipo.Trim();
        activo.Responsable = dto.Responsable.Trim();
        activo.NumeroFactura = Normalizar(dto.NumeroFactura);
        activo.FechaFactura = dto.FechaFactura;
        activo.NombreProveedor = Normalizar(dto.NombreProveedor);
    }

    private static ActivoFormDto Mapear(Activo activo) => new()
    {
        Codigo = activo.Codigo,
        CodigoInventario = activo.CodigoInventario,
        DescripcionEquipo = activo.DescripcionEquipo,

        // Unidad es siempre 1 en todo el sistema (ver Aplicar); se fuerza
        // también al leer para que los registros antiguos muestren 1.
        Unidad = "1",
        CentroCostosDepartamento = activo.CentroCostosDepartamento,
        Ubicacion = activo.Ubicacion,
        Modelo = activo.Modelo,
        Serie = activo.Serie,
        Marca = activo.Marca,
        Estado = activo.Estado,
        Linea = activo.Linea,
        Tipo = activo.Tipo,
        Responsable = activo.Responsable,
        NumeroFactura = activo.NumeroFactura,
        FechaFactura = activo.FechaFactura,
        NombreProveedor = activo.NombreProveedor,
        FacturaPdfPath = activo.FacturaPdfPath
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
