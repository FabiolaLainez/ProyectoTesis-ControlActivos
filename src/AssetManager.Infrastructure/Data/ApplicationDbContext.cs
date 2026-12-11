using AssetManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Infrastructure.Data;

public sealed class ApplicationDbContext : IdentityDbContext<ApplicationUser, Rol, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ConfiguracionGeneral> ConfiguracionesGenerales => Set<ConfiguracionGeneral>();

    public DbSet<Permiso> Permisos => Set<Permiso>();

    public DbSet<RolPermiso> RolesPermisos => Set<RolPermiso>();

    public DbSet<AuditoriaLog> AuditoriaLogs => Set<AuditoriaLog>();

    public DbSet<Activo> Activos => Set<Activo>();

    public DbSet<ActivoImagen> ActivoImagenes => Set<ActivoImagen>();

    public DbSet<Depreciacion> Depreciaciones => Set<Depreciacion>();

    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();

    public DbSet<CredencialSmtp> CredencialesSmtp => Set<CredencialSmtp>();

    public DbSet<Estado> Estados => Set<Estado>();

    public DbSet<Marca> Marcas => Set<Marca>();

    public DbSet<Linea> Lineas => Set<Linea>();

    public DbSet<Proveedor> Proveedores => Set<Proveedor>();

    public DbSet<Departamento> Departamentos => Set<Departamento>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entidad =>
        {
            entidad.Property(u => u.NombreCompleto)
                .IsRequired()
                .HasMaxLength(150);

            entidad.Property(u => u.Activo)
                .HasDefaultValue(true);

            entidad.Property(u => u.FechaCreacion)
                .IsRequired();

            entidad.Property(u => u.DebeCambiarPassword)
                .HasDefaultValue(false);

            entidad.Property(u => u.DesactivadoPorInactividad)
                .HasDefaultValue(false);

            entidad.Property(u => u.CodigoReactivacionHash)
                .HasMaxLength(500);

            entidad.HasIndex(u => u.Activo);
        });

        builder.Entity<Rol>(entidad =>
        {
            entidad.Property(r => r.Descripcion)
                .HasMaxLength(250);
        });

        builder.Entity<Permiso>(entidad =>
        {
            entidad.ToTable("Permisos");
            entidad.HasKey(p => p.Id);
            entidad.Property(p => p.Clave).IsRequired().HasMaxLength(100);
            entidad.Property(p => p.Modulo).IsRequired().HasMaxLength(50);
            entidad.Property(p => p.Accion).IsRequired().HasMaxLength(50);
            entidad.Property(p => p.Descripcion).IsRequired().HasMaxLength(250);
            entidad.HasIndex(p => p.Clave).IsUnique();
            entidad.HasIndex(p => new { p.Modulo, p.Accion });
        });

        builder.Entity<RolPermiso>(entidad =>
        {
            entidad.ToTable("RolesPermisos");
            entidad.HasKey(rp => new { rp.RolId, rp.PermisoId });

            entidad.HasOne(rp => rp.Rol)
                .WithMany(r => r.RolesPermisos)
                .HasForeignKey(rp => rp.RolId)
                .OnDelete(DeleteBehavior.Cascade);

            entidad.HasOne(rp => rp.Permiso)
                .WithMany(p => p.RolesPermisos)
                .HasForeignKey(rp => rp.PermisoId)
                .OnDelete(DeleteBehavior.Cascade);

            entidad.HasIndex(rp => rp.PermisoId);
        });

        builder.Entity<ConfiguracionGeneral>(entidad =>
        {
            entidad.ToTable("ConfiguracionGeneral");
            entidad.HasKey(c => c.Id);
            entidad.Property(c => c.Id).ValueGeneratedNever();
            entidad.Property(c => c.NombreEmpresa).IsRequired().HasMaxLength(200);
            entidad.Property(c => c.Telefono).HasMaxLength(50);
            entidad.Property(c => c.Direccion).HasMaxLength(300);
            entidad.Property(c => c.EmailContacto).HasMaxLength(256);
            entidad.Property(c => c.ImagenesPath).IsRequired().HasMaxLength(500);
            entidad.Property(c => c.LogoPath).HasMaxLength(500);
            entidad.Property(c => c.ModificadoPor).HasMaxLength(150);
            entidad.Property(c => c.AniosVidaUtil).HasDefaultValue(5);
            entidad.Property(c => c.EmailsNotificacionBajas).HasMaxLength(500);
            entidad.Property(c => c.EmailsEncargadoAf).HasMaxLength(500);
        });

        builder.Entity<Activo>(entidad =>
        {
            entidad.ToTable("Activos");
            entidad.HasKey(a => a.Id);
            entidad.Property(a => a.Codigo).IsRequired().HasMaxLength(50);
            entidad.Property(a => a.CodigoInventario).IsRequired().HasMaxLength(20);
            entidad.Property(a => a.DescripcionEquipo).IsRequired().HasMaxLength(200);
            entidad.Property(a => a.Unidad).HasMaxLength(50);
            entidad.Property(a => a.CentroCostosDepartamento).IsRequired().HasMaxLength(150);
            entidad.Property(a => a.Ubicacion).IsRequired().HasMaxLength(150);
            entidad.Property(a => a.Modelo).HasMaxLength(100);
            entidad.Property(a => a.Serie).HasMaxLength(100);
            entidad.Property(a => a.Marca).IsRequired().HasMaxLength(100);
            entidad.Property(a => a.Estado).IsRequired().HasMaxLength(100);
            entidad.Property(a => a.Linea).IsRequired().HasMaxLength(100);
            entidad.Property(a => a.Tipo).IsRequired().HasMaxLength(100);
            entidad.Property(a => a.Responsable).IsRequired().HasMaxLength(150);
            entidad.Property(a => a.NumeroFactura).HasMaxLength(50);
            entidad.Property(a => a.NombreProveedor).HasMaxLength(150);
            entidad.Property(a => a.FacturaPdfPath).HasMaxLength(500);

            // Índices únicos para evitar duplicados y índices de apoyo a los filtros del listado.
            entidad.HasIndex(a => a.Codigo).IsUnique();
            entidad.HasIndex(a => a.CodigoInventario).IsUnique();
            entidad.HasIndex(a => a.Estado);
            entidad.HasIndex(a => a.Marca);
            entidad.HasIndex(a => a.Responsable);
        });

        builder.Entity<ActivoImagen>(entidad =>
        {
            entidad.ToTable("ActivoImagenes");
            entidad.HasKey(i => i.Id);
            entidad.Property(i => i.Ruta).IsRequired().HasMaxLength(500);

            entidad.HasOne(i => i.Activo)
                .WithMany(a => a.Imagenes)
                .HasForeignKey(i => i.ActivoId)
                .OnDelete(DeleteBehavior.Cascade);

            entidad.HasIndex(i => i.ActivoId);
        });

        builder.Entity<Estado>(entidad =>
        {
            entidad.ToTable("Estados");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
            entidad.HasIndex(e => e.Nombre).IsUnique();
        });

        builder.Entity<Marca>(entidad =>
        {
            entidad.ToTable("Marcas");
            entidad.HasKey(m => m.Id);
            entidad.Property(m => m.Nombre).IsRequired().HasMaxLength(100);
            entidad.HasIndex(m => m.Nombre).IsUnique();
        });

        builder.Entity<Linea>(entidad =>
        {
            entidad.ToTable("Lineas");
            entidad.HasKey(l => l.Id);
            entidad.Property(l => l.Nombre).IsRequired().HasMaxLength(100);
            entidad.HasIndex(l => l.Nombre).IsUnique();
        });

        builder.Entity<Proveedor>(entidad =>
        {
            entidad.ToTable("Proveedores");
            entidad.HasKey(p => p.Id);
            entidad.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
            entidad.HasIndex(p => p.Nombre).IsUnique();
        });

        builder.Entity<Departamento>(entidad =>
        {
            entidad.ToTable("Departamentos");
            entidad.HasKey(d => d.Id);
            entidad.Property(d => d.Nombre).IsRequired().HasMaxLength(100);
            entidad.Property(d => d.CuentaDepartamento).HasMaxLength(20);
            entidad.HasIndex(d => d.Nombre).IsUnique();
        });

        builder.Entity<Depreciacion>(entidad =>
        {
            entidad.ToTable("Depreciaciones");
            entidad.HasKey(d => d.Id);
            entidad.Property(d => d.CodigoActivo).IsRequired().HasMaxLength(50);
            entidad.Property(d => d.DescripcionActivo).HasMaxLength(200);
            entidad.Property(d => d.ValorAdquisicion).HasPrecision(18, 2);
            entidad.Property(d => d.ValorResidual).HasPrecision(18, 2);
            entidad.Property(d => d.TasaDepreciacion).HasPrecision(18, 4);
            entidad.Property(d => d.PorcentajeResidual).HasPrecision(18, 4);
            entidad.Property(d => d.ValorDepreciacionAnual).HasPrecision(18, 2);
            entidad.Property(d => d.NumeroCompra).HasMaxLength(50);
            entidad.Property(d => d.NombreProveedor).HasMaxLength(150);
            entidad.Property(d => d.TipoDepreciacion).IsRequired().HasMaxLength(20);
            entidad.Property(d => d.MetodoDepreciacion).IsRequired().HasMaxLength(50);
            entidad.Property(d => d.RegistradoPor).HasMaxLength(150);

            // Un solo cálculo de depreciación por activo: el índice único es
            // la garantía ante accesos simultáneos; la validación en el
            // servicio da el mensaje amigable en el formulario.
            entidad.HasIndex(d => d.CodigoActivo).IsUnique();
        });

        builder.Entity<CredencialSmtp>(entidad =>
        {
            entidad.ToTable("CredencialesSmtp");
            entidad.HasKey(c => c.Id);
            entidad.Property(c => c.Id).ValueGeneratedNever();
            entidad.Property(c => c.Password).IsRequired().HasMaxLength(500);
        });

        builder.Entity<Notificacion>(entidad =>
        {
            entidad.ToTable("Notificaciones");
            entidad.HasKey(n => n.Id);
            entidad.Property(n => n.Tipo).IsRequired().HasMaxLength(50);
            entidad.Property(n => n.CodigoActivo).IsRequired().HasMaxLength(50);
            entidad.Property(n => n.DescripcionActivo).HasMaxLength(200);
            entidad.Property(n => n.CentroCostosDepartamento).HasMaxLength(150);
            entidad.Property(n => n.Responsable).HasMaxLength(150);
            entidad.Property(n => n.EstadoActivo).IsRequired().HasMaxLength(100);
            entidad.Property(n => n.Asunto).IsRequired().HasMaxLength(300);
            entidad.Property(n => n.CuerpoHtml).IsRequired();
            entidad.Property(n => n.Destinatarios).IsRequired().HasMaxLength(500);
            entidad.Property(n => n.EstadoEnvio).IsRequired().HasMaxLength(20);
            entidad.Property(n => n.ErrorEnvio).HasMaxLength(500);
            entidad.Property(n => n.EstadoAutorizacion).IsRequired().HasMaxLength(30)
                .HasDefaultValue(EstadosAutorizacion.Pendiente);
            entidad.Property(n => n.JefeApruebaPor).HasMaxLength(200);
            entidad.Property(n => n.EncargadoApruebaPor).HasMaxLength(200);
            entidad.Property(n => n.RechazoPor).HasMaxLength(200);
            entidad.Property(n => n.RechazoMotivo).HasMaxLength(500);

            // Índices para el historial: consulta por activo (evita duplicados)
            // y filtros del listado por tipo, estado y fecha.
            entidad.HasIndex(n => new { n.Tipo, n.CodigoActivo });
            entidad.HasIndex(n => n.EstadoEnvio);
            entidad.HasIndex(n => n.EstadoAutorizacion);
            entidad.HasIndex(n => n.FechaGeneracion);
        });

        builder.Entity<AuditoriaLog>(entidad =>
        {
            entidad.ToTable("AuditoriaLogs");
            entidad.HasKey(a => a.Id);
            entidad.Property(a => a.Id).ValueGeneratedOnAdd();
            entidad.Property(a => a.UsuarioId).HasMaxLength(450);
            entidad.Property(a => a.UsuarioNombre).IsRequired().HasMaxLength(150);
            entidad.Property(a => a.Accion).IsRequired().HasMaxLength(30);
            entidad.Property(a => a.Entidad).IsRequired().HasMaxLength(100);
            entidad.Property(a => a.EntidadId).HasMaxLength(100);
            entidad.Property(a => a.Ip).HasMaxLength(64);
            entidad.Property(a => a.Notas).HasMaxLength(500);
            entidad.Property(a => a.Fecha).IsRequired();

            // Índices requeridos para consultas globales y para el historial por entidad de la Fase 2.
            entidad.HasIndex(a => a.Fecha);
            entidad.HasIndex(a => new { a.Entidad, a.EntidadId });
            entidad.HasIndex(a => new { a.UsuarioId, a.Fecha });
        });
    }
}
