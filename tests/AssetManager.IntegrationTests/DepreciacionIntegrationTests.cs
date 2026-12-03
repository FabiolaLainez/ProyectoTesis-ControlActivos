using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.IntegrationTests;

public sealed class DepreciacionIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Depreciacion_sin_autenticar_redirige_al_login()
    {
        var respuesta = await Client.GetAsync("/Depreciacion");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/Login",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Usuario_sin_permiso_no_puede_acceder_a_depreciacion()
    {
        await CrearRolAsync("SoloInicioDepreciacion");

        var usuario = await CrearUsuarioAsync(
            "sinpermiso.depreciacion@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            "SoloInicioDepreciacion");

        await IniciarSesionAsync(usuario.Email!, "Clave123!");

        var respuesta = await Client.GetAsync("/Depreciacion");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Administrador_puede_ver_formulario_y_datos_del_activo()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Depreciacion?codigo=371");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Depreciación", texto);
        Assert.Contains("Fecha de adquisición", texto);

        // El campo no debe ofrecer el "0.00" como si ya hubiera un importe y la
        // vida útil se deriva de las fechas, por lo que es de solo lectura.
        Assert.DoesNotContain("placeholder=\"0.00\"", html);

        var campoAnios = Regex.Match(
            html,
            "<input[^>]*name=\"Depreciacion.AniosVidaUtil\"[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(campoAnios.Success, "No se encontró el campo de años de vida útil.");
        Assert.Contains("readonly", campoAnios.Value, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/js/depreciacion.js", html);
        Assert.Contains("Valor de adquisición", texto);
        Assert.Contains("Fecha de inicio de depreciación", texto);
        Assert.Contains("Fecha final de depreciación", texto);
        Assert.Contains("Tasa de depreciación", texto);
        Assert.Contains("Años de vida útil", texto);
        Assert.Contains("Depreciación anual", texto);
        Assert.Contains("% de residual", texto);
        Assert.Contains("No. de compras", texto);
        Assert.Contains("Nombre de proveedor", texto);
        Assert.Contains("Método de depreciación", texto);
        Assert.Contains("Línea recta", texto);

        // La depreciación mensual y su selector de tipo se eliminaron.
        Assert.DoesNotContain("Valor de depreciación mensual", texto);
        Assert.DoesNotContain("Tipo de depreciación", texto);

        // La pantalla ocupa todo el ancho, con el patrón visual de Activos.
        Assert.Contains("page-header", html);
        Assert.DoesNotContain("depreciacion-hero", html);
        Assert.DoesNotContain("depreciacion-summary", html);

        // El activo queda como línea de solo lectura en la cabecera.
        Assert.Contains(">Activo:</span>", html);
        Assert.DoesNotContain("depreciacion-selector", html);

        // El valor de mercado se eliminó del sistema completo.
        Assert.DoesNotContain("name=\"Depreciacion.ValorMercado\"", html);
        Assert.DoesNotContain("Valor del mercado", texto);

        Assert.Equal("1", ObtenerValorInput(html, "Depreciacion.TasaDepreciacion"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.FechaAdquisicion"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.FechaInicioDepreciacion"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.FechaFinalDepreciacion"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.ValorAdquisicion"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.AniosVidaUtil"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.NumeroCompra"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.NombreProveedor"));
        Assert.DoesNotContain("Valor del activo", texto, StringComparison.OrdinalIgnoreCase);

        var indiceMenu = html.IndexOf("menuConfiguracion", StringComparison.Ordinal);
        var indiceEnlace = html.IndexOf("href=\"/Depreciacion\"", StringComparison.Ordinal);

        // Depreciación es un módulo independiente: su enlace va antes del grupo Configuración.
        Assert.True(indiceMenu >= 0, "No se encontró el grupo Configuración.");
        Assert.True(indiceEnlace >= 0 && indiceEnlace < indiceMenu);
    }

    [Fact]
    public async Task Cambiar_activo_mantiene_los_campos_vacios()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Depreciacion?codigo=372&nueva=true");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Cama hospitalaria eléctrica", texto);
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.FechaAdquisicion"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.ValorAdquisicion"));
        Assert.DoesNotContain("name=\"Depreciacion.ValorDepreciacionMensual\"", html);
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.NumeroCompra"));
        Assert.Equal(string.Empty, ObtenerValorInput(html, "Depreciacion.NombreProveedor"));
    }

    [Fact]
    public async Task Configuracion_no_muestra_la_tarjeta_de_depreciacion()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Configuracion");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // La depreciación ya no vive dentro de Configuración: es un módulo
        // independiente accesible desde el menú lateral.
        Assert.DoesNotContain("Abrir depreciación", texto);
        Assert.DoesNotContain("Cálculo de depreciación de activos fijos", texto);
        Assert.Contains("href=\"/Depreciacion\"", html);
    }

    [Fact]
    public async Task Post_valido_guarda_la_depreciacion_en_la_base()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2029-03-15",
                ["Depreciacion.ValorAdquisicion"] = "28500",
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.AniosVidaUtil"] = "5",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            });

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var destino = respuesta.Headers.Location?.OriginalString ?? "/Depreciacion";
        var formulario = await Client.GetAsync(destino);
        var html = await formulario.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, formulario.StatusCode);
        Assert.Contains("se guardó correctamente", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Historial de depreciación", texto);
        Assert.Contains("Registrado por", texto);

        var guardadas = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Count(d => d.CodigoActivo == "371" && d.AniosVidaUtil == 5)));

        Assert.Equal(1, guardadas);
    }

    [Fact]
    public async Task La_depreciacion_anual_se_calcula_con_los_anios_de_vida_util()
    {
        await IniciarSesionComoAdministradorAsync();

        // 10% de residual: 28,500 − 2,850 = 25,650 ÷ 5 años = 5,130 al año.
        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2029-03-15",
                ["Depreciacion.ValorAdquisicion"] = "28500",
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.PorcentajeResidual"] = "10",
                ["Depreciacion.AniosVidaUtil"] = string.Empty,
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            });

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var guardado = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Select(d => new
            {
                d.AniosVidaUtil,
                d.TasaDepreciacion,
                d.PorcentajeResidual,
                d.ValorResidual,
                d.ValorDepreciacionAnual
            }).Single()));

        Assert.Equal(5, guardado.AniosVidaUtil);
        Assert.Equal(1m, guardado.TasaDepreciacion);
        Assert.Equal(10m, guardado.PorcentajeResidual);
        Assert.Equal(2850m, guardado.ValorResidual);
        Assert.Equal(5130m, guardado.ValorDepreciacionAnual);

        // La depreciación mensual ya no existe: el tipo se fija en Anual.
        var tipos = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Select(d => d.TipoDepreciacion).Distinct().ToList()));

        Assert.Equal(new[] { "Anual" }, tipos);
    }

    [Fact]
    public async Task Post_invalido_muestra_errores_de_validacion()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = string.Empty,
                ["Depreciacion.FechaInicioDepreciacion"] = string.Empty,
                ["Depreciacion.TasaDepreciacion"] = string.Empty,
                ["Depreciacion.AniosVidaUtil"] = string.Empty,
                ["Depreciacion.MetodoDepreciacion"] = string.Empty
            });

        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Seleccione un activo.", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("El valor de adquisición es obligatorio.", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("La fecha de inicio de depreciación es obligatoria.", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Los años de vida útil son obligatorios.", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("El método de depreciación es obligatorio.", texto, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Listado_muestra_equipos_con_filtros_y_botones_de_accion()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Depreciacion");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // Un único campo de búsqueda, igual que el módulo de activos.
        Assert.Contains("name=\"Busqueda\"", html);
        Assert.Contains("name=\"PageSize\"", html);
        Assert.Contains("placeholder=\"Por código, nombre, modelo, serie, marca o departamento\"", html);
        Assert.Contains("filtros-card", html);

        // Cada equipo permite depreciarlo, ver su historial o imprimir su
        // depreciación individual.
        Assert.Contains(">Depreciar</a>", html);
        Assert.Contains(">Historial</a>", html);
        Assert.Contains(">Imprimir</a>", html);
        Assert.Contains("Depreciacion/Reporte?codigo=", html);

        // La lista no lleva campos de captura.
        Assert.DoesNotContain("id=\"formDepreciacion\"", html);
        Assert.DoesNotContain("name=\"Depreciacion.ValorAdquisicion\"", html);

        Assert.Contains("Catálogo de equipos", texto);
    }

    [Fact]
    public async Task Listado_depreciados_solo_muestra_los_que_tienen_calculo()
    {
        await IniciarSesionComoAdministradorAsync();
        await CrearCalculoDePruebaAsync();

        var filtrado = await Client.GetAsync("/Depreciacion?SoloDepreciados=true");
        var html = await filtrado.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, filtrado.StatusCode);
        Assert.Contains(">Depreciados</a>", html);
        Assert.Contains("ya tienen una depreciación calculada", texto);

        // Solo el371 tiene cálculo guardado.
        Assert.Contains("Monitor de signos vitales", texto);
        Assert.Equal(1, ContarFilasDeEquipos(html));

        // Sin el filtro aparece el catálogo completo.
        var completo = await Client.GetAsync("/Depreciacion");
        var htmlCompleto = await completo.Content.ReadAsStringAsync();

        Assert.Contains("00372", htmlCompleto);
        Assert.True(
            ContarFilasDeEquipos(htmlCompleto) > 1,
            "El listado sin filtro debe mostrar más equipos que el filtrado.");
    }

    /// <summary>Cuenta las filas del catálogo: cada equipo tiene su código en negrita.</summary>
    private static int ContarFilasDeEquipos(string html) =>
        Regex.Matches(html, "<td class=\"fw-semibold\">").Count;

    [Fact]
    public async Task Listado_muestra_equipos_y_el_formulario_se_abre_al_depreciar()
    {
        await IniciarSesionComoAdministradorAsync();

        // Por defecto solo hay listado: filtros y equipos, sin datos que llenar.
        var listado = await Client.GetAsync("/Depreciacion");
        var htmlListado = await listado.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.DoesNotContain("id=\"formDepreciacion\"", htmlListado);
        Assert.DoesNotContain("name=\"Depreciacion.ValorAdquisicion\"", htmlListado);
        Assert.Contains("name=\"Busqueda\"", htmlListado);
        Assert.Contains(">Depreciar</a>", htmlListado);

        // Al pulsar "Depreciar" aparece el formulario y desaparece el listado.
        var formulario = await Client.GetAsync("/Depreciacion?codigo=371");
        var htmlFormulario = await formulario.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, formulario.StatusCode);
        Assert.Contains("id=\"formDepreciacion\"", htmlFormulario);
        Assert.Contains("name=\"Depreciacion.ValorAdquisicion\"", htmlFormulario);
        Assert.DoesNotContain(">Depreciar</a>", htmlFormulario);
        Assert.Contains("Cancelar", htmlFormulario);
    }

    [Fact]
    public async Task Listado_tiene_boton_nueva_depreciacion_con_desplegable_de_equipo()
    {
        await IniciarSesionComoAdministradorAsync();

        var listado = await Client.GetAsync("/Depreciacion");
        var htmlListado = await listado.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.Contains("Nueva depreciación", htmlListado);
        Assert.Contains("nueva=true", htmlListado);

        // El botón abre un formulario vacío con el campo de autocompletado
        // para elegir equipo escribiendo el código o el nombre.
        var nueva = await Client.GetAsync("/Depreciacion?nueva=true");
        var htmlNueva = await nueva.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, nueva.StatusCode);
        Assert.Contains("id=\"formDepreciacion\"", htmlNueva);
        Assert.Contains("id=\"filtroEquipo\"", htmlNueva);
        Assert.Contains("name=\"Depreciacion.CodigoActivo\"", htmlNueva);
        Assert.Contains("Escriba el código o el nombre del equipo", htmlNueva);
        Assert.Contains("id=\"datosEquipos\"", htmlNueva);
        Assert.Contains("value=\"371\"", htmlNueva);
        Assert.Contains("Monitor de signos vitales", htmlNueva);
    }

    [Fact]
    public async Task Historial_del_equipo_muestra_sus_calculos_con_acciones()
    {
        await IniciarSesionComoAdministradorAsync();
        await CrearCalculoDePruebaAsync();

        var respuesta = await Client.GetAsync("/Depreciacion/Historial?codigo=371");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Historial de depreciación", texto);
        Assert.Contains("Monitor de signos vitales", texto);
        Assert.Contains(">Depreciar</a>", html);
        Assert.Contains(">Detalle</a>", html);
        Assert.Contains(">Editar</a>", html);
        Assert.Contains(">Eliminar</button>", html);

        // Arriba, el historial completo imprimible; en cada fila, el
        // cálculo individual.
        Assert.Contains(">Ver historial</a>", html);
        Assert.Contains("historial=true", html);
        Assert.Contains(">Imprimir</a>", html);
    }

    [Fact]
    public async Task Busqueda_unica_cubre_todos_los_campos_del_equipo()
    {
        await IniciarSesionComoAdministradorAsync();

        // El activo 371 es "Monitor de signos vitales", inventario 00371,
        // modelo IntelliVue MX40, serie PH-2024-001 y marca Philips.
        var terminosDel371 = new[]
        {
            "371",
            "00371",
            "signos vitales",
            "IntelliVue",
            "PH-2024-001",
            "Philips"
        };

        foreach (var termino in terminosDel371)
        {
            var html = await BuscarAsync(termino);

            Assert.Contains("Monitor de signos vitales", html);
            Assert.DoesNotContain("Cama hospitalaria eléctrica", html);
        }

        // El departamento es común a varios equipos: la búsqueda trae a todos.
        var porDepartamento = await BuscarAsync("Enfermería");
        Assert.Contains("Monitor de signos vitales", porDepartamento);
        Assert.Contains("Cama hospitalaria eléctrica", porDepartamento);

        var sinCoincidencias = await BuscarAsync("zzz-no-existe");
        var textoVacio = WebUtility.HtmlDecode(sinCoincidencias);

        Assert.Contains("No se encontraron equipos", textoVacio);
    }

    private async Task<string> BuscarAsync(string termino)
    {
        var respuesta = await Client.GetAsync(
            $"/Depreciacion?Busqueda={Uri.EscapeDataString(termino)}");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // Se devuelve decodificado para poder comparar textos con acentos.
        return WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Vida_util_se_calcula_desde_las_fechas()
    {
        await IniciarSesionComoAdministradorAsync();

        // No se envía AniosVidaUtil: debe derivarse de las fechas (piso).
        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2026-12-31",
                ["Depreciacion.ValorAdquisicion"] = "12000",
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            },
            rutaToken: "/Depreciacion?nueva=true");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var guardadas = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Count(d =>
                d.CodigoActivo == "371"
                && d.ValorAdquisicion == 12000m
                && d.AniosVidaUtil == 2)));

        Assert.Equal(1, guardadas);
    }

    [Fact]
    public async Task Editar_carga_el_calculo_y_actualiza()
    {
        await IniciarSesionComoAdministradorAsync();
        var id = await CrearCalculoDePruebaAsync();

        var carga = await Client.GetAsync($"/Depreciacion/Editar?id={id}");
        var htmlCarga = await carga.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, carga.StatusCode);
        Assert.Contains("Editando cálculo", htmlCarga);

        // SQLite y SQL Server devuelven la escala decimal distinta, así que se
        // compara el valor y no la cadena renderizada.
        var valorCargado = ObtenerValorInput(htmlCarga, "Depreciacion.ValorAdquisicion");
        Assert.True(
            decimal.TryParse(valorCargado, NumberStyles.Number, CultureInfo.InvariantCulture, out var valor)
                && valor == 28500m,
            $"Se esperaba un valor de adquisición de 28500 y llegó '{valorCargado}'.");

        Assert.Equal("5", ObtenerValorInput(htmlCarga, "Depreciacion.AniosVidaUtil"));

        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["IdEdicion"] = id.ToString(),
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2030-03-15",
                ["Depreciacion.ValorAdquisicion"] = "30000",
                ["Depreciacion.TasaDepreciacion"] = "2",
                ["Depreciacion.AniosVidaUtil"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            },
            rutaToken: "/Depreciacion?nueva=true");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        // La vida útil enviada (1) se ignora: el servidor la recalcula a 6.
        var actualizadas = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Count(d =>
                d.Id == id
                && d.ValorAdquisicion == 30000m
                && d.AniosVidaUtil == 6)));

        Assert.Equal(1, actualizadas);

        var totales = await ConsultarDbAsync(db => Task.FromResult(db.Depreciaciones.Count()));
        Assert.Equal(1, totales);
    }

    [Fact]
    public async Task Detalle_muestra_la_ficha_del_calculo()
    {
        await IniciarSesionComoAdministradorAsync();
        var id = await CrearCalculoDePruebaAsync();

        var respuesta = await Client.GetAsync($"/Depreciacion/Detalle?id={id}");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Detalle de la depreciación", texto);
        Assert.Contains("Años de vida útil", texto);
        Assert.Contains("Depreciación anual", texto);
        Assert.Contains("Valor residual", texto);
        Assert.DoesNotContain("Depreciación mensual", texto);
        Assert.Contains("Registrado por", texto);
        Assert.Contains("Volver al listado", texto);

        // El cálculo de la ficha se imprime de forma individual: el id viaja
        // como segmento de la ruta, igual que en el enlace Editar.
        Assert.Contains(">Imprimir</a>", html);
        Assert.Contains($"/Depreciacion/Reporte/{id}", html);
    }

    [Fact]
    public async Task Detalle_con_id_inexistente_redirige_al_listado()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Depreciacion/Detalle?id=999999");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Depreciacion",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Eliminar_quita_el_calculo_de_la_base()
    {
        await IniciarSesionComoAdministradorAsync();
        var id = await CrearCalculoDePruebaAsync();

        var respuesta = await PostFormAsync(
            $"/Depreciacion/Eliminar?id={id}",
            new Dictionary<string, string?>(),
            rutaToken: "/Depreciacion?nueva=true");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var restantes = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Count(d => d.Id == id)));

        Assert.Equal(0, restantes);
    }

    [Fact]
    public async Task Cabecera_tiene_guardar_imprimir_manuales_y_salir()
    {
        await IniciarSesionComoAdministradorAsync();

        // Listado: los botones de acción, sin "Guardar" (no hay formulario).
        var listado = await Client.GetAsync("/Depreciacion");
        var htmlListado = await listado.Content.ReadAsStringAsync();
        var textoListado = WebUtility.HtmlDecode(htmlListado);

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.Contains("Nueva depreciación", textoListado);
        Assert.Contains("/Depreciacion/Reporte", htmlListado);
        Assert.Contains("href=\"/Activos/Manuales\"", htmlListado);
        Assert.DoesNotContain("Guardar cálculo", textoListado);

        // "Salir" vuelve a la pantalla principal de depreciación, sin cerrar
        // la sesión.
        var salir = Regex.Match(
            htmlListado,
            "<a[^>]*>\\s*Salir\\s*</a>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(salir.Success, "No se encontró el botón Salir.");
        Assert.Contains("href=\"/Depreciacion\"", salir.Value);

        // Con el formulario abierto aparece "Guardar" y el reporte del equipo.
        var formulario = await Client.GetAsync("/Depreciacion?codigo=371");
        var htmlFormulario = await formulario.Content.ReadAsStringAsync();
        var textoFormulario = WebUtility.HtmlDecode(htmlFormulario);

        Assert.Equal(HttpStatusCode.OK, formulario.StatusCode);
        Assert.Contains("Guardar cálculo", textoFormulario);
        Assert.Contains("href=\"/Activos/Manuales\"", htmlFormulario);

        var salirFormulario = Regex.Match(
            htmlFormulario,
            "<a[^>]*>\\s*Salir\\s*</a>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(salirFormulario.Success, "No se encontró el botón Salir.");
        Assert.Contains("href=\"/Depreciacion\"", salirFormulario.Value);

        var imprimir = Regex.Match(
            htmlFormulario,
            "<a[^>]*href=\"([^\"]*Depreciacion/Reporte[^\"]*)\"[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(imprimir.Success, "No se encontró el botón Imprimir.");
        Assert.Contains("codigo=371", imprimir.Groups[1].Value);
    }

    [Fact]
    public async Task Reporte_se_renderiza_sin_sidebar_y_con_el_historial()
    {
        await IniciarSesionComoAdministradorAsync();

        // La base de prueba no siembra logo: se configura para verificar que
        // el encabezado de la hoja lo incluye.
        await ConsultarDbAsync(async db =>
        {
            var configuracion = await db.ConfiguracionesGenerales.SingleAsync();
            configuracion.LogoPath = "uploads/logos/prueba-logo.png";
            await db.SaveChangesAsync();
            return true;
        });

        using (var alcance = Factory.Services.CreateScope())
        {
            alcance.ServiceProvider
                .GetRequiredService<IConfiguracionService>()
                .InvalidarCache();
        }

        await CrearCalculoDePruebaAsync();

        // Reporte general: todos los cálculos, con su propio layout de impresión.
        var general = await Client.GetAsync("/Depreciacion/Reporte");
        var htmlGeneral = await general.Content.ReadAsStringAsync();
        var textoGeneral = WebUtility.HtmlDecode(htmlGeneral);

        Assert.Equal(HttpStatusCode.OK, general.StatusCode);
        Assert.DoesNotContain("id=\"sidebarMenu\"", htmlGeneral);
        Assert.DoesNotContain("menuConfiguracion", htmlGeneral);
        Assert.Contains("Historial de depreciaciones", textoGeneral);
        Assert.Contains("Monitor de signos vitales", textoGeneral);
        Assert.Contains("Registrado por", textoGeneral);
        Assert.Contains("window.print()", htmlGeneral);

        // El reporte general usa el formato de ficha, igual que la hoja del
        // activo: secciones con título y rejilla dt/dd, sin tabla.
        Assert.Contains("<h3 class=\"ficha-seccion-titulo\">", htmlGeneral);
        Assert.Contains("<dt>Registrado por</dt>", htmlGeneral);
        Assert.DoesNotContain("<table", htmlGeneral);

        // Reporte de un equipo: ficha completa con todos los datos.
        var equipo = await Client.GetAsync("/Depreciacion/Reporte?codigo=371");
        var htmlEquipo = await equipo.Content.ReadAsStringAsync();
        var textoEquipo = WebUtility.HtmlDecode(htmlEquipo);

        Assert.Equal(HttpStatusCode.OK, equipo.StatusCode);
        Assert.DoesNotContain("id=\"sidebarMenu\"", htmlEquipo);
        Assert.Contains("Historial de depreciaciones · 371", textoEquipo);
        Assert.Contains("Monitor de signos vitales", textoEquipo);

        // Datos del activo, como en el formulario de depreciación.
        Assert.Contains("Datos del activo", textoEquipo);
        Assert.Contains("<dt>Inventario</dt>", htmlEquipo);
        Assert.Contains("00371", textoEquipo);
        Assert.Contains("Departamento", textoEquipo);
        Assert.Contains("Ubicación", textoEquipo);
        Assert.Contains("Responsable", textoEquipo);

        // Cada cálculo se imprime como una sección de la ficha, con el mismo
        // formato (título en mayúsculas y rejilla dt/dd) que la ficha del activo.
        Assert.Contains("Cálculo #", textoEquipo);
        Assert.Contains("<h3 class=\"ficha-seccion-titulo\">", htmlEquipo);
        Assert.Contains("Fecha de adquisición", textoEquipo);
        Assert.Contains("Valor de adquisición", textoEquipo);
        Assert.Contains("HNL", textoEquipo);
        Assert.Contains("Número de compra", textoEquipo);
        Assert.Contains("Tasa de depreciación", textoEquipo);
        Assert.Contains("Años de vida útil", textoEquipo);
        Assert.Contains("Método de depreciación", textoEquipo);
        Assert.Contains("Línea recta", textoEquipo);
        Assert.Contains("Registrado por", textoEquipo);

        // Encabezado con la empresa y pie con las firmas.
        Assert.Contains("Hospital Bendaña", textoEquipo);
        Assert.Contains("class=\"ficha-logo\"", htmlEquipo);
        Assert.Contains("Elaborado por", textoEquipo);
        Assert.Contains("Revisado por", textoEquipo);
        Assert.Contains("Vo.Bo.", textoEquipo);

        // El reporte general también respeta el campo de búsqueda único.
        var porMarca = await Client.GetAsync("/Depreciacion/Reporte?Busqueda=Philips");
        var textoMarca = WebUtility.HtmlDecode(await porMarca.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, porMarca.StatusCode);
        Assert.Contains("Monitor de signos vitales", textoMarca);

        var sinCoincidencias = await Client.GetAsync("/Depreciacion/Reporte?Busqueda=zzz-no-existe");
        var textoVacio = WebUtility.HtmlDecode(await sinCoincidencias.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, sinCoincidencias.StatusCode);
        Assert.Contains("No hay cálculos de depreciación registrados", textoVacio);
    }

    [Fact]
    public async Task Reporte_del_equipo_imprime_su_unico_calculo()
    {
        await IniciarSesionComoAdministradorAsync();

        var id = await CrearCalculoDePruebaAsync(valorAdquisicion: 10000m);

        var respuesta = await Client.GetAsync("/Depreciacion/Reporte?codigo=371");
        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains($"Cálculo #{id}", html);
        Assert.Contains("<dt>Valor de adquisición</dt>", html);
    }

    [Fact]
    public async Task Reporte_imprime_el_calculo_elegido_por_id()
    {
        await IniciarSesionComoAdministradorAsync();

        var id = await CrearCalculoDePruebaAsync(valorAdquisicion: 10000m);

        var respuesta = await Client.GetAsync($"/Depreciacion/Reporte?codigo=371&id={id}");
        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains($"Cálculo #{id}", html);
        Assert.Contains("<dt>Método de depreciación</dt>", html);
    }

    [Fact]
    public async Task Reporte_rechaza_un_calculo_de_otro_activo()
    {
        await IniciarSesionComoAdministradorAsync();

        await CrearCalculoDePruebaAsync(codigo: "371", valorAdquisicion: 10000m);
        var ajeno = await CrearCalculoDePruebaAsync(codigo: "372", valorAdquisicion: 20000m);

        var respuesta = await Client.GetAsync($"/Depreciacion/Reporte?codigo=371&id={ajeno}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Depreciacion/Historial",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Reporte_con_historial_muestra_el_resumen_general()
    {
        await IniciarSesionComoAdministradorAsync();

        await CrearCalculoDePruebaAsync(valorAdquisicion: 10000m);

        var respuesta = await Client.GetAsync("/Depreciacion/Reporte?codigo=371&historial=true");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // Se conservan los datos del activo y el resumen cuenta los cálculos.
        Assert.Contains("Datos del activo", texto);
        Assert.Contains("Resumen de depreciación", texto);
        Assert.Matches(@"<dt>Total de cálculos</dt>\s*<dd>1</dd>", html);

        // Solo información general: sin el detalle de cada cálculo.
        Assert.DoesNotContain("Cálculo #", texto);
        Assert.DoesNotContain("Número de compra", texto);
        Assert.DoesNotContain("Fecha de registro", texto);
        Assert.DoesNotContain("Registrado por", texto);
    }

    [Fact]
    public async Task Reporte_general_muestra_una_seccion_por_activo()
    {
        await IniciarSesionComoAdministradorAsync();

        await CrearCalculoDePruebaAsync(codigo: "371", valorAdquisicion: 10000m);
        await CrearCalculoDePruebaAsync(codigo: "372", valorAdquisicion: 20000m);

        var respuesta = await Client.GetAsync("/Depreciacion/Reporte");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // Dos activos + la sección Resumen: una ficha por activo, sin tabla.
        Assert.Equal(3, Regex.Matches(html, "class=\"ficha-seccion-titulo\"").Count);
        Assert.DoesNotContain("<table", html);

        // Datos de identificación del activo, tomados del catálogo.
        Assert.Contains("<dt>Modelo</dt>", html);
        Assert.Contains("<dt>Serie</dt>", html);
        Assert.Contains("<dd>00371</dd>", html);

        // Detalle completo del cálculo, igual que la ficha individual.
        Assert.Contains("<dt>Valor de adquisición</dt>", html);
        Assert.Contains("<dt>Método de depreciación</dt>", html);
        Assert.Contains("<dt>Registrado por</dt>", html);
        Assert.Contains("<dt>Total de cálculos</dt>", html);
        Assert.Contains("Monitor de signos vitales", texto);
    }

    [Fact]
    public async Task No_se_permite_dos_calculos_para_el_mismo_activo()
    {
        await IniciarSesionComoAdministradorAsync();
        await CrearCalculoDePruebaAsync(valorAdquisicion: 10000m);

        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2026-01-01",
                ["Depreciacion.FechaFinalDepreciacion"] = "2031-01-01",
                ["Depreciacion.ValorAdquisicion"] = "20000",
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            },
            rutaToken: "/Depreciacion?nueva=true");

        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Este activo ya tiene un cálculo de depreciación", texto);

        var total = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Count(d => d.CodigoActivo == "371")));

        Assert.Equal(1, total);
    }

    [Fact]
    public async Task Reporte_con_id_inexistente_redirige_al_historial()
    {
        await IniciarSesionComoAdministradorAsync();
        await CrearCalculoDePruebaAsync();

        var respuesta = await Client.GetAsync("/Depreciacion/Reporte?codigo=371&id=999999");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Depreciacion/Historial",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("10,000", 10000)]
    [InlineData("10.000", 10000)]
    [InlineData("10,000.50", 10000.5)]
    public async Task Valor_de_adquisicion_acepta_formato_con_separadores(string texto, double esperado)
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2029-03-15",
                ["Depreciacion.ValorAdquisicion"] = texto,
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            },
            rutaToken: "/Depreciacion?nueva=true");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var guardado = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones.Select(d => d.ValorAdquisicion).Single()));

        Assert.Equal((decimal)esperado, guardado);
    }

    [Fact]
    public async Task Valor_de_adquisicion_no_numerico_muestra_error()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = "371",
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2029-03-15",
                ["Depreciacion.ValorAdquisicion"] = "no es un número",
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            },
            rutaToken: "/Depreciacion?nueva=true");

        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Ingrese un importe válido.", texto, StringComparison.OrdinalIgnoreCase);

        var guardado = await ConsultarDbAsync(db => Task.FromResult(db.Depreciaciones.Count()));
        Assert.Equal(0, guardado);
    }

    [Fact]
    public async Task El_javascript_de_depreciacion_solo_referencia_campos_del_formulario()
    {
        await IniciarSesionComoAdministradorAsync();

        var js = await Client.GetStringAsync("/js/depreciacion.js");
        var formulario = await Client.GetAsync("/Depreciacion?codigo=371");
        var html = await formulario.Content.ReadAsStringAsync();

        var referencias = Regex.Matches(js, "getElementById\\('(Depreciacion_[^']+)'\\)")
            .Select(coincidencia => coincidencia.Groups[1].Value)
            .Distinct()
            .ToList();

        Assert.NotEmpty(referencias);

        // Si el JS pide un campo que el formulario ya no tiene, se cortan
        // todas las operaciones automáticas del cálculo.
        foreach (var referencia in referencias)
        {
            Assert.Contains($"id=\"{referencia}\"", html, StringComparison.Ordinal);
        }
    }

    private async Task<int> CrearCalculoDePruebaAsync(
        string codigo = "371",
        decimal valorAdquisicion = 28500m)
    {
        var respuesta = await PostFormAsync(
            "/Depreciacion",
            new Dictionary<string, string?>
            {
                ["Depreciacion.CodigoActivo"] = codigo,
                ["Depreciacion.FechaInicioDepreciacion"] = "2024-03-15",
                ["Depreciacion.FechaFinalDepreciacion"] = "2029-03-15",
                ["Depreciacion.ValorAdquisicion"] = valorAdquisicion.ToString(CultureInfo.InvariantCulture),
                ["Depreciacion.TasaDepreciacion"] = "1",
                ["Depreciacion.MetodoDepreciacion"] = "Línea recta"
            },
            rutaToken: "/Depreciacion?nueva=true");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var id = await ConsultarDbAsync(db => Task.FromResult(
            db.Depreciaciones
                .Where(d => d.CodigoActivo == codigo && d.ValorAdquisicion == valorAdquisicion)
                .OrderByDescending(d => d.Id)
                .Select(d => d.Id)
                .FirstOrDefault()));

        Assert.True(id > 0, "No se guardó el cálculo de prueba.");
        return id;
    }

    private async Task IniciarSesionComoAdministradorAsync()
    {
        var email = "admin.depreciacion@hospitalbendana.com";
        var usuario = await CrearUsuarioAsync(
            email,
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await IniciarSesionAsync(usuario.Email!, "Clave123!");
    }

    private static string ObtenerValorInput(string html, string nombre)
    {
        var input = Regex.Match(
            html,
            $"<input[^>]*name=\"{Regex.Escape(nombre)}\"[^>]*>",
            RegexOptions.CultureInvariant);

        Assert.True(input.Success, $"No se encontró el input '{nombre}'.");

        var valor = Regex.Match(
            input.Value,
            "value=\"([^\"]*)\"",
            RegexOptions.CultureInvariant);

        return valor.Success
            ? WebUtility.HtmlDecode(valor.Groups[1].Value)
            : string.Empty;
    }
}
