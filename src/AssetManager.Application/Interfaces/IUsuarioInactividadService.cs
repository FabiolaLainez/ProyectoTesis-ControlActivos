namespace AssetManager.Application.Interfaces;

/// <summary>Desactiva las cuentas que no registran accesos durante el periodo configurado.</summary>
public interface IUsuarioInactividadService
{
    /// <summary>Desactiva las cuentas inactivas y devuelve la cantidad de cuentas afectadas.</summary>
    Task<int> DesactivarInactivosAsync(CancellationToken cancellationToken = default);
}
