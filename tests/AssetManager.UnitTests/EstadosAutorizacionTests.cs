using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;

namespace AssetManager.UnitTests;

public sealed class EstadosAutorizacionTests
{
    [Fact]
    public void Etapa_del_jefe_admite_al_jefe_y_al_administrador()
    {
        Assert.Null(EstadosAutorizacion.ValidarEtapa(
            EstadosAutorizacion.Pendiente,
            new[] { RolesSistema.JefeDepartamento }));

        Assert.Null(EstadosAutorizacion.ValidarEtapa(
            EstadosAutorizacion.Pendiente,
            new[] { RolesSistema.Administrador }));
    }

    [Fact]
    public void Etapa_del_jefe_rechaza_al_encargado_y_a_consulta()
    {
        Assert.NotNull(EstadosAutorizacion.ValidarEtapa(
            EstadosAutorizacion.Pendiente,
            new[] { RolesSistema.EncargadoAf }));

        Assert.NotNull(EstadosAutorizacion.ValidarEtapa(
            EstadosAutorizacion.Pendiente,
            new[] { RolesSistema.Consulta }));
    }

    [Fact]
    public void Etapa_del_encargado_admite_al_encargado_y_al_administrador()
    {
        Assert.Null(EstadosAutorizacion.ValidarEtapa(
            EstadosAutorizacion.PendienteEncargado,
            new[] { RolesSistema.EncargadoAf }));

        Assert.Null(EstadosAutorizacion.ValidarEtapa(
            EstadosAutorizacion.PendienteEncargado,
            new[] { RolesSistema.Administrador }));
    }

    [Fact]
    public void Etapa_del_encargado_rechaza_al_jefe()
    {
        Assert.NotNull(EstadosAutorizacion.ValidarEtapa(
            EstadosAutorizacion.PendienteEncargado,
            new[] { RolesSistema.JefeDepartamento }));
    }

    [Fact]
    public void Estados_resueltos_no_admiten_nuevas_acciones()
    {
        Assert.Contains(
            "ya fue autorizada",
            EstadosAutorizacion.ValidarEtapa(
                EstadosAutorizacion.Autorizada,
                new[] { RolesSistema.Administrador }));

        Assert.Contains(
            "rechazada",
            EstadosAutorizacion.ValidarEtapa(
                EstadosAutorizacion.Rechazada,
                new[] { RolesSistema.Administrador }));
    }

    [Fact]
    public void Estado_desconocido_se_rechaza()
    {
        Assert.NotNull(EstadosAutorizacion.ValidarEtapa("Cualquiera", new[] { RolesSistema.Administrador }));
    }
}
