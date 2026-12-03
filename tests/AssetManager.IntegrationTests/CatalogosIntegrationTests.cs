using System.Net;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;

namespace AssetManager.IntegrationTests;

public sealed class CatalogosIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Estados_muestra_la_lista_con_alta_edicion_y_baja()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Catalogos/Estado");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Estados", texto);
        Assert.Contains("Operativo", texto);
        Assert.Contains("En mantenimiento", texto);
        Assert.Contains(">Agregar</button>", html);
        Assert.Contains(">Editar</a>", html);
        Assert.Contains(">Eliminar</button>", html);
    }

    [Fact]
    public async Task Menu_lateral_incluye_los_cinco_catalogos()
    {
        await IniciarSesionComoAdministradorAsync();

        var html = await (await Client.GetAsync("/Activos")).Content.ReadAsStringAsync();

        Assert.Contains("menuCatalogos", html);
        Assert.Contains("href=\"/Catalogos/Estado\"", html);
        Assert.Contains("href=\"/Catalogos/Marca\"", html);
        Assert.Contains("href=\"/Catalogos/Linea\"", html);
        Assert.Contains("href=\"/Catalogos/Proveedor\"", html);
        Assert.Contains("href=\"/Catalogos/Departamento\"", html);
    }

    [Fact]
    public async Task Alta_con_nombre_repetido_muestra_error_de_unicidad()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Catalogos/Crear",
            new Dictionary<string, string?>
            {
                ["Formulario.Tipo"] = "Estado",
                ["Formulario.Nombre"] = "Operativo"
            },
            rutaToken: "/Catalogos/Estado");

        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Ya existe «Operativo» en el catálogo de estados", texto);
    }

    [Fact]
    public async Task Alta_nueva_se_guarda_y_puede_eliminar()
    {
        await IniciarSesionComoAdministradorAsync();

        var alta = await PostFormAsync(
            "/Catalogos/Crear",
            new Dictionary<string, string?>
            {
                ["Formulario.Tipo"] = "Estado",
                ["Formulario.Nombre"] = "Baja por donación"
            },
            rutaToken: "/Catalogos/Estado");

        Assert.Equal(HttpStatusCode.Redirect, alta.StatusCode);

        var listado = WebUtility.HtmlDecode(
            await (await Client.GetAsync("/Catalogos/Estado")).Content.ReadAsStringAsync());

        Assert.Contains("Baja por donación", listado);

        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Estados
                .Where(estado => estado.Nombre == "Baja por donación")
                .Select(estado => estado.Id)
                .FirstOrDefault()));

        Assert.True(id > 0, "No se guardó el estado de prueba.");

        var baja = await PostFormAsync(
            $"/Catalogos/Eliminar?id={id}&tipo=Estado",
            new Dictionary<string, string?>(),
            rutaToken: "/Catalogos/Estado");

        Assert.Equal(HttpStatusCode.Redirect, baja.StatusCode);

        var restantes = await ConsultarDbAsync(db => Task.FromResult(
            db.Estados.Count(estado => estado.Nombre == "Baja por donación")));

        Assert.Equal(0, restantes);
    }

    [Fact]
    public async Task Baja_bloqueada_mientras_un_activo_lo_use()
    {
        await IniciarSesionComoAdministradorAsync();

        // "Operativo" es el estado de los activos de prueba.
        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Estados
                .Where(estado => estado.Nombre == "Operativo")
                .Select(estado => estado.Id)
                .FirstOrDefault()));

        Assert.True(id > 0, "No existe el estado Operativo en la base de prueba.");

        var respuesta = await PostFormAsync(
            $"/Catalogos/Eliminar?id={id}&tipo=Estado",
            new Dictionary<string, string?>(),
            rutaToken: "/Catalogos/Estado");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        // El resultado llega como aviso tras la redirección.
        var destino = respuesta.Headers.Location?.OriginalString ?? "/Catalogos/Estado";
        var texto = WebUtility.HtmlDecode(
            await (await Client.GetAsync(destino)).Content.ReadAsStringAsync());

        Assert.Contains("No se puede eliminar «Operativo»: lo están usando", texto);

        var sigue = await ConsultarDbAsync(db => Task.FromResult(
            db.Estados.Count(estado => estado.Nombre == "Operativo")));

        Assert.Equal(1, sigue);
    }

    [Fact]
    public async Task Renombrar_propaga_el_cambio_a_los_activos()
    {
        await IniciarSesionComoAdministradorAsync();

        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Estados
                .Where(estado => estado.Nombre == "Operativo")
                .Select(estado => estado.Id)
                .FirstOrDefault()));

        var respuesta = await PostFormAsync(
            "/Catalogos/Actualizar",
            new Dictionary<string, string?>
            {
                ["Formulario.Tipo"] = "Estado",
                ["Formulario.Id"] = id.ToString(),
                ["Formulario.Nombre"] = "Operativo nuevo"
            },
            rutaToken: $"/Catalogos/Estado?editar={id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var actualizados = await ConsultarDbAsync(db => Task.FromResult(
            db.Activos.Count(activo => activo.Estado == "Operativo nuevo")));

        Assert.True(actualizados > 0, "El cambio no se propagó a los activos.");

        var quedan = await ConsultarDbAsync(db => Task.FromResult(
            db.Activos.Count(activo => activo.Estado == "Operativo")));

        Assert.Equal(0, quedan);
    }

    [Fact]
    public async Task Renombrar_a_un_nombre_repetido_muestra_error()
    {
        await IniciarSesionComoAdministradorAsync();

        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Estados
                .Where(estado => estado.Nombre == "Operativo")
                .Select(estado => estado.Id)
                .FirstOrDefault()));

        var respuesta = await PostFormAsync(
            "/Catalogos/Actualizar",
            new Dictionary<string, string?>
            {
                ["Formulario.Tipo"] = "Estado",
                ["Formulario.Id"] = id.ToString(),
                ["Formulario.Nombre"] = "En mantenimiento"
            },
            rutaToken: $"/Catalogos/Estado?editar={id}");

        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Ya existe «En mantenimiento» en el catálogo de estados", texto);
    }

    [Fact]
    public async Task Edicion_carga_el_nombre_en_el_formulario()
    {
        await IniciarSesionComoAdministradorAsync();

        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Estados
                .Where(estado => estado.Nombre == "Operativo")
                .Select(estado => estado.Id)
                .FirstOrDefault()));

        var respuesta = await Client.GetAsync($"/Catalogos/Estado?editar={id}");
        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Editar «Operativo»", WebUtility.HtmlDecode(html));
        Assert.Contains("value=\"Operativo\"", html);
        Assert.Contains("Actualizar", html);
    }

    [Fact]
    public async Task Departamentos_muestra_la_lista_con_cuenta_contable()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Catalogos/Departamento");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Departamentos", texto);
        Assert.Contains("Administración", texto);
        Assert.Contains("Consulta Externa", texto);
        Assert.Contains("Cuenta contable", texto);
        Assert.Contains(">Agregar</button>", html);
        Assert.Contains(">Editar</a>", html);
        Assert.Contains(">Eliminar</button>", html);
    }

    [Fact]
    public async Task Alta_de_departamento_guarda_la_cuenta_contable()
    {
        await IniciarSesionComoAdministradorAsync();

        var alta = await PostFormAsync(
            "/Catalogos/Crear",
            new Dictionary<string, string?>
            {
                ["Formulario.Tipo"] = "Departamento",
                ["Formulario.Nombre"] = "Imagenología",
                ["Formulario.CuentaContable"] = "1.1.05"
            },
            rutaToken: "/Catalogos/Departamento");

        Assert.Equal(HttpStatusCode.Redirect, alta.StatusCode);

        var listado = WebUtility.HtmlDecode(
            await (await Client.GetAsync("/Catalogos/Departamento")).Content.ReadAsStringAsync());

        Assert.Contains("Imagenología", listado);
        Assert.Contains("1.1.05", listado);

        var guardado = await ConsultarDbAsync(db => Task.FromResult(
            db.Departamentos
                .Where(d => d.Nombre == "Imagenología")
                .Select(d => d.CuentaContable)
                .FirstOrDefault()));

        Assert.Equal("1.1.05", guardado);
    }

    [Fact]
    public async Task Baja_de_departamento_bloqueada_mientras_un_activo_lo_use()
    {
        await IniciarSesionComoAdministradorAsync();

        // "Enfermería" es el departamento de los activos de prueba.
        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Departamentos
                .Where(d => d.Nombre == "Enfermería")
                .Select(d => d.Id)
                .FirstOrDefault()));

        Assert.True(id > 0, "No existe el departamento Enfermería en la base de prueba.");

        var respuesta = await PostFormAsync(
            $"/Catalogos/Eliminar?id={id}&tipo=Departamento",
            new Dictionary<string, string?>(),
            rutaToken: "/Catalogos/Departamento");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var destino = respuesta.Headers.Location?.OriginalString ?? "/Catalogos/Departamento";
        var texto = WebUtility.HtmlDecode(
            await (await Client.GetAsync(destino)).Content.ReadAsStringAsync());

        Assert.Contains("No se puede eliminar «Enfermería»: lo están usando", texto);

        var sigue = await ConsultarDbAsync(db => Task.FromResult(
            db.Departamentos.Count(d => d.Nombre == "Enfermería")));

        Assert.Equal(1, sigue);
    }

    [Fact]
    public async Task Renombrar_departamento_propaga_el_cambio_a_los_activos()
    {
        await IniciarSesionComoAdministradorAsync();

        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Departamentos
                .Where(d => d.Nombre == "Consulta Externa")
                .Select(d => d.Id)
                .FirstOrDefault()));

        Assert.True(id > 0, "No existe el departamento Consulta Externa en la base de prueba.");

        var respuesta = await PostFormAsync(
            "/Catalogos/Actualizar",
            new Dictionary<string, string?>
            {
                ["Formulario.Tipo"] = "Departamento",
                ["Formulario.Id"] = id.ToString(),
                ["Formulario.Nombre"] = "Consulta externa norte",
                ["Formulario.CuentaContable"] = "1.1.09"
            },
            rutaToken: $"/Catalogos/Departamento?editar={id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var actualizados = await ConsultarDbAsync(db => Task.FromResult(
            db.Activos.Count(a => a.CentroCostosDepartamento == "Consulta externa norte")));

        Assert.True(actualizados > 0, "El cambio no se propagó a los activos.");

        var quedan = await ConsultarDbAsync(db => Task.FromResult(
            db.Activos.Count(a => a.CentroCostosDepartamento == "Consulta Externa")));

        Assert.Equal(0, quedan);

        var cuenta = await ConsultarDbAsync(db => Task.FromResult(
            db.Departamentos
                .Where(d => d.Id == id)
                .Select(d => d.CuentaContable)
                .FirstOrDefault()));

        Assert.Equal("1.1.09", cuenta);
    }

    [Fact]
    public async Task Formulario_de_activo_ofrece_los_departamentos_de_la_base()
    {
        await IniciarSesionComoAdministradorAsync();

        // Se da de alta un departamento nuevo y debe aparecer en el selector
        // del formulario de activos, que antes usaba una lista estática.
        var alta = await PostFormAsync(
            "/Catalogos/Crear",
            new Dictionary<string, string?>
            {
                ["Formulario.Tipo"] = "Departamento",
                ["Formulario.Nombre"] = "Rayos X"
            },
            rutaToken: "/Catalogos/Departamento");

        Assert.Equal(HttpStatusCode.Redirect, alta.StatusCode);

        var html = await (await Client.GetAsync("/Activos/Crear")).Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Contains("Administración", texto);
        Assert.Contains("Consulta Externa", texto);
        Assert.Contains("Rayos X", texto);
    }

    private async Task IniciarSesionComoAdministradorAsync()
    {
        var email = "admin.catalogos@hospitalbendana.com";
        var usuario = await CrearUsuarioAsync(
            email,
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await IniciarSesionAsync(usuario.Email!, "Clave123!");
    }
}
