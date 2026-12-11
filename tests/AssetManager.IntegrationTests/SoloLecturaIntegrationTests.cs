using System.Net;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;

namespace AssetManager.IntegrationTests;

/// <summary>
/// El rol Consulta es de solo lectura en todos los módulos: puede consultar
/// pantallas y reportes, pero ninguna acción de edición está a su alcance,
/// ni en el servidor ni en los botones de la interfaz.
/// </summary>
public sealed class SoloLecturaIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Consulta_puede_abrir_las_pantallas_de_consulta()
    {
        await IniciarSesionComoConsultaAsync();

        var rutas = new[]
        {
            "/Depreciacion",
            "/Depreciacion/Historial?codigo=371",
            "/Depreciacion/Reporte",
            "/Activos",
            "/Activos/Detalle?codigo=371",
            "/Catalogos/Estado",
            "/Catalogos/Marca",
            "/Catalogos/Departamento",
            "/Configuracion",
            "/Usuarios",
            "/Roles",
            "/Auditoria",
            "/Notificaciones/Configuracion"
        };

        foreach (var ruta in rutas)
        {
            var respuesta = await Client.GetAsync(ruta);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        }
    }

    [Fact]
    public async Task Consulta_no_puede_abrir_formularios_de_edicion()
    {
        await IniciarSesionComoConsultaAsync();

        var rutas = new[]
        {
            "/Activos/Crear",
            "/Activos/Editar?codigo=371",
            "/Usuarios/Crear",
            "/Usuarios/Editar?id=x",
            "/Roles/Crear",
            "/Roles/Editar?id=x",
            "/Depreciacion/Editar?id=1"
        };

        foreach (var ruta in rutas)
        {
            var respuesta = await Client.GetAsync(ruta);

            Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
            Assert.Contains(
                "/Account/AccesoDenegado",
                respuesta.Headers.Location?.OriginalString ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Consulta_no_puede_guardar_ni_eliminar_en_ningun_modulo()
    {
        await IniciarSesionComoConsultaAsync();

        // Todas las pruebas usan el token del listado de depreciación: el
        // antiforgery no depende de la página destino, sino de la sesión.
        var peticiones = new (string Ruta, Dictionary<string, string?> Campos)[]
        {
            ("/Depreciacion", new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2029-03-15",
                ["Depreciacion.ValorAdquisicion"] = "28500",
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            }),
            ("/Depreciacion/Eliminar?id=1&codigo=371", new Dictionary<string, string?>()),
            ("/Configuracion", new Dictionary<string, string?>()),
            ("/Activos/Crear", new Dictionary<string, string?>()),
            ("/Usuarios/Crear", new Dictionary<string, string?>()),
            ("/Roles/Crear", new Dictionary<string, string?>()),
            ("/Catalogos/Crear", new Dictionary<string, string?>()),
            ("/Catalogos/Actualizar", new Dictionary<string, string?>()),
            ("/Catalogos/Eliminar?tipo=Estado&id=1", new Dictionary<string, string?>()),
            ("/Notificaciones/Configuracion", new Dictionary<string, string?>())
        };

        foreach (var (ruta, campos) in peticiones)
        {
            var respuesta = await PostFormAsync(ruta, campos, rutaToken: "/Depreciacion");

            Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
            Assert.Contains(
                "/Account/AccesoDenegado",
                respuesta.Headers.Location?.OriginalString ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }

        // Ninguno de los intentos modificó datos en la base.
        var depreciaciones = await ConsultarDbAsync(db => Task.FromResult(db.Depreciaciones.Count()));
        Assert.Equal(0, depreciaciones);
    }

    [Fact]
    public async Task Consulta_no_abre_el_formulario_de_depreciacion_por_url()
    {
        await IniciarSesionComoConsultaAsync();

        foreach (var ruta in new[] { "/Depreciacion?nueva=true", "/Depreciacion?codigo=371" })
        {
            var respuesta = await Client.GetAsync(ruta);
            var html = await respuesta.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.DoesNotContain("id=\"formDepreciacion\"", html);
            Assert.DoesNotContain("name=\"Depreciacion.ValorAdquisicion\"", html);
        }

        // El listado sigue visible para consultar.
        var listado = await Client.GetAsync("/Depreciacion");
        var htmlListado = await listado.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.Contains("name=\"Busqueda\"", htmlListado);
        Assert.Contains(">Historial</a>", htmlListado);
    }

    [Fact]
    public async Task Consulta_no_ve_botones_de_edicion_en_depreciacion()
    {
        // Se crea un cálculo como administrador para tener algo que revisar.
        var admin = await CrearUsuarioAsync(
            "admin.sololectura@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await IniciarSesionAsync(admin.Email!, "Clave123!");

        var guardado = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2029-03-15",
                ["Depreciacion.ValorAdquisicion"] = "28500",
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            });

        Assert.Equal(HttpStatusCode.Redirect, guardado.StatusCode);

        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones
                .Where(d => d.CodigoActivo == "371")
                .OrderByDescending(d => d.Id)
                .Select(d => d.Id)
                .FirstOrDefault()));

        Assert.True(id > 0, "No se guardó el cálculo de prueba.");

        // Se cierra la sesión del administrador para entrar con Consulta.
        var token = await ObtenerTokenAntiforgeryAsync("/Depreciacion?nueva=true");
        var salida = await Client.PostAsync(
            "/Account/Logout",
            new FormUrlEncodedContent(
                [new KeyValuePair<string, string>("__RequestVerificationToken", token)]));

        Assert.Equal(HttpStatusCode.Redirect, salida.StatusCode);

        await IniciarSesionComoConsultaAsync();

        // Listado: sin "Nueva depreciación" ni "Depreciar"; "Historial" sí.
        var listado = await Client.GetAsync("/Depreciacion");
        var htmlListado = await listado.Content.ReadAsStringAsync();
        var textoListado = WebUtility.HtmlDecode(htmlListado);

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.DoesNotContain("Nueva depreciación", textoListado);
        Assert.DoesNotContain(">Depreciar</a>", htmlListado);
        Assert.Contains(">Historial</a>", htmlListado);

        // Historial: solo "Detalle"; nada de crear, editar ni eliminar.
        var historial = await Client.GetAsync("/Depreciacion/Historial?codigo=371");
        var htmlHistorial = await historial.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, historial.StatusCode);
        Assert.Contains(">Detalle</a>", htmlHistorial);
        Assert.DoesNotContain(">Depreciar</a>", htmlHistorial);
        Assert.DoesNotContain(">Editar</a>", htmlHistorial);
        Assert.DoesNotContain(">Eliminar</button>", htmlHistorial);

        // Ficha del cálculo: sin botón "Editar".
        var detalle = await Client.GetAsync($"/Depreciacion/Detalle?id={id}");
        var htmlDetalle = await detalle.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, detalle.StatusCode);
        Assert.Contains("Volver al listado", htmlDetalle);
        Assert.DoesNotContain(">Editar</a>", htmlDetalle);

        // El reporte imprimible sigue siendo de solo lectura.
        var reporte = await Client.GetAsync("/Depreciacion/Reporte");
        Assert.Equal(HttpStatusCode.OK, reporte.StatusCode);
    }

    [Fact]
    public async Task Consulta_no_ve_botones_de_edicion_en_otros_modulos()
    {
        await IniciarSesionComoConsultaAsync();

        var activos = await Client.GetAsync("/Activos");
        var htmlActivos = await activos.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, activos.StatusCode);
        Assert.DoesNotContain("Nuevo activo", htmlActivos);
        Assert.DoesNotContain(">Editar</a>", htmlActivos);
        Assert.Contains(">Detalle</a>", htmlActivos);

        var catalogos = await Client.GetAsync("/Catalogos/Estado");
        var htmlCatalogos = await catalogos.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, catalogos.StatusCode);
        Assert.DoesNotContain("Nuevo elemento", htmlCatalogos);
        Assert.DoesNotContain(">Editar</a>", htmlCatalogos);
        Assert.DoesNotContain(">Eliminar</button>", htmlCatalogos);

        var configuracion = await Client.GetAsync("/Configuracion");
        var htmlConfiguracion = await configuracion.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, configuracion.StatusCode);
        Assert.DoesNotContain("Guardar configuración", htmlConfiguracion);

        var usuarios = await Client.GetAsync("/Usuarios");
        var htmlUsuarios = await usuarios.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, usuarios.StatusCode);
        Assert.DoesNotContain("Nuevo usuario", htmlUsuarios);
        Assert.DoesNotContain(">Editar</a>", htmlUsuarios);

        var roles = await Client.GetAsync("/Roles");
        var htmlRoles = await roles.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, roles.StatusCode);
        Assert.DoesNotContain("Nuevo rol", htmlRoles);
        Assert.DoesNotContain(">Editar</a>", htmlRoles);
    }

    private async Task IniciarSesionComoConsultaAsync()
    {
        var usuario = await CrearUsuarioAsync(
            "consulta.sololectura@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await IniciarSesionAsync(usuario.Email!, "Clave123!");
    }
}
