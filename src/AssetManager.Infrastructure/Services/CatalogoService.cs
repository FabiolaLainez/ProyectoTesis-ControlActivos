using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Catalogos;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Infrastructure.Services;

/// <summary>
/// Altas, ediciones y bajas de los catálogos de activos. Los nombres son
/// únicos dentro de cada catálogo; al eliminar se comprueba que ningún activo
/// lo use y al renombrar el cambio se propaga a los activos afectados.
/// </summary>
public sealed class CatalogoService : ICatalogoService
{
    private readonly ApplicationDbContext _dbContext;

    public CatalogoService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CatalogoItemDto>> ListarAsync(
        TipoCatalogo tipo,
        CancellationToken cancellationToken = default)
    {
        var consulta = tipo switch
        {
            TipoCatalogo.Estado => _dbContext.Estados.AsNoTracking()
                .Select(e => new CatalogoItemDto { Id = e.Id, Nombre = e.Nombre }),
            TipoCatalogo.Marca => _dbContext.Marcas.AsNoTracking()
                .Select(m => new CatalogoItemDto { Id = m.Id, Nombre = m.Nombre }),
            TipoCatalogo.Linea => _dbContext.Lineas.AsNoTracking()
                .Select(l => new CatalogoItemDto { Id = l.Id, Nombre = l.Nombre }),
            TipoCatalogo.Proveedor => _dbContext.Proveedores.AsNoTracking()
                .Select(p => new CatalogoItemDto { Id = p.Id, Nombre = p.Nombre }),
            TipoCatalogo.Departamento => _dbContext.Departamentos.AsNoTracking()
                .Select(d => new CatalogoItemDto
                {
                    Id = d.Id,
                    Nombre = d.Nombre,
                    CuentaDepartamento = d.CuentaDepartamento
                }),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Catálogo no reconocido.")
        };

        return await consulta.OrderBy(x => x.Nombre).ToListAsync(cancellationToken);
    }

    public async Task<ResultadoOperacion> CrearAsync(
        TipoCatalogo tipo,
        string nombre,
        string? cuentaDepartamento = null,
        CancellationToken cancellationToken = default)
    {
        var nuevo = nombre?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(nuevo))
        {
            return ResultadoOperacion.Error("El nombre es obligatorio.");
        }

        var normalizado = nuevo.ToLower();

        switch (tipo)
        {
            case TipoCatalogo.Estado:
                if (await _dbContext.Estados.AnyAsync(e => e.Nombre.ToLower() == normalizado, cancellationToken))
                {
                    return Repetido(tipo, nuevo);
                }

                _dbContext.Estados.Add(new Estado { Nombre = nuevo });
                break;

            case TipoCatalogo.Marca:
                if (await _dbContext.Marcas.AnyAsync(m => m.Nombre.ToLower() == normalizado, cancellationToken))
                {
                    return Repetido(tipo, nuevo);
                }

                _dbContext.Marcas.Add(new Marca { Nombre = nuevo });
                break;

            case TipoCatalogo.Linea:
                if (await _dbContext.Lineas.AnyAsync(l => l.Nombre.ToLower() == normalizado, cancellationToken))
                {
                    return Repetido(tipo, nuevo);
                }

                _dbContext.Lineas.Add(new Linea { Nombre = nuevo });
                break;

            case TipoCatalogo.Proveedor:
                if (await _dbContext.Proveedores.AnyAsync(p => p.Nombre.ToLower() == normalizado, cancellationToken))
                {
                    return Repetido(tipo, nuevo);
                }

                _dbContext.Proveedores.Add(new Proveedor { Nombre = nuevo });
                break;

            case TipoCatalogo.Departamento:
                if (await _dbContext.Departamentos.AnyAsync(d => d.Nombre.ToLower() == normalizado, cancellationToken))
                {
                    return Repetido(tipo, nuevo);
                }

                _dbContext.Departamentos.Add(new Departamento
                {
                    Nombre = nuevo,
                    CuentaDepartamento = NormalizarCuentaDepartamento(cuentaDepartamento)
                });
                break;

            default:
                return ResultadoOperacion.Error("Catálogo no reconocido.");
        }

        var guardado = await GuardarAsync(cancellationToken);

        if (guardado is not null)
        {
            return ResultadoOperacion.Error(guardado);
        }

        return ResultadoOperacion.Ok($"Se creó «{nuevo}» en el catálogo de {tipo.Titulo().ToLowerInvariant()}.");
    }

    public async Task<ResultadoOperacion> ActualizarAsync(
        TipoCatalogo tipo,
        int id,
        string nombre,
        string? cuentaDepartamento = null,
        CancellationToken cancellationToken = default)
    {
        var nuevo = nombre?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(nuevo))
        {
            return ResultadoOperacion.Error("El nombre es obligatorio.");
        }

        var normalizado = nuevo.ToLower();
        var anterior = string.Empty;

        switch (tipo)
        {
            case TipoCatalogo.Estado:
                {
                    var entidad = await _dbContext.Estados.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    if (await _dbContext.Estados.AnyAsync(
                            e => e.Id != id && e.Nombre.ToLower() == normalizado, cancellationToken))
                    {
                        return Repetido(tipo, nuevo);
                    }

                    anterior = entidad.Nombre;
                    entidad.Nombre = nuevo;
                    break;
                }

            case TipoCatalogo.Marca:
                {
                    var entidad = await _dbContext.Marcas.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    if (await _dbContext.Marcas.AnyAsync(
                            m => m.Id != id && m.Nombre.ToLower() == normalizado, cancellationToken))
                    {
                        return Repetido(tipo, nuevo);
                    }

                    anterior = entidad.Nombre;
                    entidad.Nombre = nuevo;
                    break;
                }

            case TipoCatalogo.Linea:
                {
                    var entidad = await _dbContext.Lineas.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    if (await _dbContext.Lineas.AnyAsync(
                            l => l.Id != id && l.Nombre.ToLower() == normalizado, cancellationToken))
                    {
                        return Repetido(tipo, nuevo);
                    }

                    anterior = entidad.Nombre;
                    entidad.Nombre = nuevo;
                    break;
                }

            case TipoCatalogo.Proveedor:
                {
                    var entidad = await _dbContext.Proveedores.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    if (await _dbContext.Proveedores.AnyAsync(
                            p => p.Id != id && p.Nombre.ToLower() == normalizado, cancellationToken))
                    {
                        return Repetido(tipo, nuevo);
                    }

                    anterior = entidad.Nombre;
                    entidad.Nombre = nuevo;
                    break;
                }

            case TipoCatalogo.Departamento:
                {
                    var entidad = await _dbContext.Departamentos.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    if (await _dbContext.Departamentos.AnyAsync(
                            d => d.Id != id && d.Nombre.ToLower() == normalizado, cancellationToken))
                    {
                        return Repetido(tipo, nuevo);
                    }

                    anterior = entidad.Nombre;
                    entidad.Nombre = nuevo;
                    entidad.CuentaDepartamento = NormalizarCuentaDepartamento(cuentaDepartamento);
                    break;
                }

            default:
                return ResultadoOperacion.Error("Catálogo no reconocido.");
        }

        // El cambio se propaga a los activos que ya usaban el nombre anterior.
        var actualizados = 0;

        if (!string.Equals(anterior, nuevo, StringComparison.OrdinalIgnoreCase))
        {
            var afectados = await ActivosQueUsanAsync(tipo, anterior, cancellationToken);
            Asignar(tipo, afectados, nuevo);
            actualizados = afectados.Count;
        }

        var guardado = await GuardarAsync(cancellationToken);

        if (guardado is not null)
        {
            return ResultadoOperacion.Error(guardado);
        }

        return actualizados > 0
            ? ResultadoOperacion.Ok(
                $"Se renombró «{anterior}» a «{nuevo}» y se actualizó {actualizados} activo(s).")
            : ResultadoOperacion.Ok($"Se actualizó «{nuevo}» en el catálogo de {tipo.Titulo().ToLowerInvariant()}.");
    }

    public async Task<ResultadoOperacion> EliminarAsync(
        TipoCatalogo tipo,
        int id,
        CancellationToken cancellationToken = default)
    {
        string nombre;

        switch (tipo)
        {
            case TipoCatalogo.Estado:
                {
                    var entidad = await _dbContext.Estados.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    var enUso = await ActivosQueUsanAsync(tipo, entidad.Nombre, cancellationToken);

                    if (enUso.Count > 0)
                    {
                        return EnUso(entidad.Nombre, enUso.Count);
                    }

                    nombre = entidad.Nombre;
                    _dbContext.Estados.Remove(entidad);
                    break;
                }

            case TipoCatalogo.Marca:
                {
                    var entidad = await _dbContext.Marcas.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    var enUso = await ActivosQueUsanAsync(tipo, entidad.Nombre, cancellationToken);

                    if (enUso.Count > 0)
                    {
                        return EnUso(entidad.Nombre, enUso.Count);
                    }

                    nombre = entidad.Nombre;
                    _dbContext.Marcas.Remove(entidad);
                    break;
                }

            case TipoCatalogo.Linea:
                {
                    var entidad = await _dbContext.Lineas.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    var enUso = await ActivosQueUsanAsync(tipo, entidad.Nombre, cancellationToken);

                    if (enUso.Count > 0)
                    {
                        return EnUso(entidad.Nombre, enUso.Count);
                    }

                    nombre = entidad.Nombre;
                    _dbContext.Lineas.Remove(entidad);
                    break;
                }

            case TipoCatalogo.Proveedor:
                {
                    var entidad = await _dbContext.Proveedores.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    var enUso = await ActivosQueUsanAsync(tipo, entidad.Nombre, cancellationToken);

                    if (enUso.Count > 0)
                    {
                        return EnUso(entidad.Nombre, enUso.Count);
                    }

                    nombre = entidad.Nombre;
                    _dbContext.Proveedores.Remove(entidad);
                    break;
                }

            case TipoCatalogo.Departamento:
                {
                    var entidad = await _dbContext.Departamentos.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

                    if (entidad is null)
                    {
                        return NoExiste();
                    }

                    var enUso = await ActivosQueUsanAsync(tipo, entidad.Nombre, cancellationToken);

                    if (enUso.Count > 0)
                    {
                        return EnUso(entidad.Nombre, enUso.Count);
                    }

                    nombre = entidad.Nombre;
                    _dbContext.Departamentos.Remove(entidad);
                    break;
                }

            default:
                return ResultadoOperacion.Error("Catálogo no reconocido.");
        }

        var guardado = await GuardarAsync(cancellationToken);

        if (guardado is not null)
        {
            return ResultadoOperacion.Error(guardado);
        }

        return ResultadoOperacion.Ok(
            $"Se eliminó «{nombre}» del catálogo de {tipo.Titulo().ToLowerInvariant()}.");
    }

    /// <summary>Activos que tienen asignado el valor indicado del catálogo.</summary>
    private async Task<List<Activo>> ActivosQueUsanAsync(
        TipoCatalogo tipo,
        string valor,
        CancellationToken cancellationToken)
    {
        switch (tipo)
        {
            case TipoCatalogo.Estado:
                return await _dbContext.Activos
                    .Where(a => a.Estado == valor)
                    .ToListAsync(cancellationToken);

            case TipoCatalogo.Marca:
                return await _dbContext.Activos
                    .Where(a => a.Marca == valor)
                    .ToListAsync(cancellationToken);

            case TipoCatalogo.Linea:
                return await _dbContext.Activos
                    .Where(a => a.Linea == valor)
                    .ToListAsync(cancellationToken);

            case TipoCatalogo.Proveedor:
                return await _dbContext.Activos
                    .Where(a => a.NombreProveedor == valor)
                    .ToListAsync(cancellationToken);

            case TipoCatalogo.Departamento:
                return await _dbContext.Activos
                    .Where(a => a.CentroCostosDepartamento == valor)
                    .ToListAsync(cancellationToken);

            default:
                throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Catálogo no reconocido.");
        }
    }

    /// <summary>Escribe el valor nuevo en los activos afectados.</summary>
    private static void Asignar(TipoCatalogo tipo, List<Activo> activos, string valor)
    {
        switch (tipo)
        {
            case TipoCatalogo.Estado:
                foreach (var activo in activos)
                {
                    activo.Estado = valor;
                }

                break;

            case TipoCatalogo.Marca:
                foreach (var activo in activos)
                {
                    activo.Marca = valor;
                }

                break;

            case TipoCatalogo.Linea:
                foreach (var activo in activos)
                {
                    activo.Linea = valor;
                }

                break;

            case TipoCatalogo.Proveedor:
                foreach (var activo in activos)
                {
                    activo.NombreProveedor = valor;
                }

                break;

            case TipoCatalogo.Departamento:
                foreach (var activo in activos)
                {
                    activo.CentroCostosDepartamento = valor;
                }

                break;
        }
    }

    /// <summary>Recorta la cuenta de departamento y la vacía si solo trae espacios.</summary>
    private static string? NormalizarCuentaDepartamento(string? cuentaDepartamento) =>
        string.IsNullOrWhiteSpace(cuentaDepartamento) ? null : cuentaDepartamento.Trim();

    /// <summary>Guarda los cambios; devuelve el mensaje de error o null si todo fue bien.</summary>
    private async Task<string?> GuardarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException)
        {
            return "No se pudieron guardar los cambios del catálogo.";
        }
    }

    private static ResultadoOperacion Repetido(TipoCatalogo tipo, string nombre) =>
        ResultadoOperacion.Error($"Ya existe «{nombre}» en el catálogo de {tipo.Titulo().ToLowerInvariant()}.");

    private static ResultadoOperacion EnUso(string nombre, int cantidad) =>
        ResultadoOperacion.Error(
            $"No se puede eliminar «{nombre}»: lo están usando {cantidad} activo(s).");

    private static ResultadoOperacion NoExiste() =>
        ResultadoOperacion.Error("El elemento no existe en el catálogo.");
}
