using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.IntegrationTests;

public sealed class ActivosIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Activos_sin_autenticar_redirige_al_login()
    {
        var respuesta = await Client.GetAsync("/Activos");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/Login",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Usuario_sin_permiso_no_puede_acceder_a_activos()
    {
        await CrearRolAsync("SoloInicioActivos");

        var usuario = await CrearUsuarioAsync(
            "sinpermiso.activos@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            "SoloInicioActivos");

        await IniciarSesionAsync(usuario.Email!, "Clave123!");

        var respuesta = await Client.GetAsync("/Activos");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Administrador_puede_ver_listado_y_formulario()
    {
        await IniciarSesionComoAdministradorAsync();

        var listado = await Client.GetAsync("/Activos");
        var htmlListado = await listado.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.Contains("371", htmlListado);
        Assert.Contains("00371", htmlListado);
        Assert.Contains("Nuevo activo", htmlListado);
        Assert.Contains("menuConfiguracion", htmlListado);
        Assert.DoesNotContain("Categorías de activos", htmlListado);

        var indiceMenuConfiguracion = htmlListado.IndexOf("menuConfiguracion", StringComparison.Ordinal);
        var indiceEnlaceActivos = htmlListado.IndexOf("href=\"/Activos\"", StringComparison.Ordinal);

        // Activos es un módulo independiente: su enlace va antes del grupo Configuración.
        Assert.True(indiceMenuConfiguracion >= 0, "No se encontró el grupo Configuración.");
        Assert.True(indiceEnlaceActivos >= 0 && indiceEnlaceActivos < indiceMenuConfiguracion);

        var crear = await Client.GetAsync("/Activos/Crear");
        var htmlCrear = await crear.Content.ReadAsStringAsync();
        var textoCrear = WebUtility.HtmlDecode(htmlCrear);

        Assert.Equal(HttpStatusCode.OK, crear.StatusCode);
        Assert.Contains("Nuevo activo", htmlCrear);
        Assert.Contains("Se genera automáticamente como número consecutivo.", htmlCrear);
        Assert.Contains("name=\"Imagenes\"", htmlCrear);
        Assert.Contains("multiple", htmlCrear);
        Assert.Contains("Hasta 5 imágenes", htmlCrear);
        Assert.Contains("Mobiliario y equipo de oficina", htmlCrear);
        Assert.Contains("Arrendamientos", htmlCrear);
        Assert.Contains("name=\"Activo.Responsable\"", htmlCrear);
        Assert.Contains("María López", textoCrear);
        Assert.Contains("Alquiler", htmlCrear);
        Assert.Contains("Arrendamiento-propio", htmlCrear);
        Assert.Contains("Los campos de la factura son opcionales", htmlCrear);
        Assert.DoesNotContain("Se administra en Configuración", htmlCrear);
        Assert.DoesNotContain("Datos eléctricos", htmlCrear);
        Assert.Contains("readonly", htmlCrear);
        var codigo = ObtenerValorInput(htmlCrear, "Activo.Codigo");
        var codigoInventario = ObtenerValorInput(htmlCrear, "Activo.CodigoInventario");
        Assert.Matches(@"^\d+$", codigo);
        Assert.Equal(codigo.PadLeft(5, '0'), codigoInventario);

        var indiceIdentificacion = htmlCrear.IndexOf("Identificación", StringComparison.Ordinal);
        var indiceUbicacion = htmlCrear.IndexOf("Activo.Ubicacion", StringComparison.Ordinal);
        var indiceModelo = htmlCrear.IndexOf("Activo.Modelo", StringComparison.Ordinal);
        var indiceSerie = htmlCrear.IndexOf("Activo.Serie", StringComparison.Ordinal);
        var indiceClasificacion = htmlCrear.IndexOf("Clasificación", StringComparison.Ordinal);
        var indiceResponsable = htmlCrear.IndexOf("Activo.Responsable", StringComparison.Ordinal);

        Assert.True(indiceIdentificacion >= 0 && indiceIdentificacion < indiceUbicacion);
        Assert.True(indiceUbicacion < indiceModelo && indiceModelo < indiceSerie);
        Assert.True(indiceSerie < indiceClasificacion);
        Assert.True(indiceClasificacion < indiceResponsable);

        var editar = await Client.GetAsync("/Activos/Editar?codigo=371");
        var htmlEditar = await editar.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Contains("Editar activo", htmlEditar);
    }

    [Fact]
    public async Task Ficha_de_impresion_trae_secciones_pie_de_firmas_y_boton_imprimir()
    {
        await IniciarSesionComoAdministradorAsync();

        foreach (var ruta in new[] { "/Activos/Crear", "/Activos/Editar?codigo=371" })
        {
            var respuesta = await Client.GetAsync(ruta);
            var html = await respuesta.Content.ReadAsStringAsync();
            var texto = WebUtility.HtmlDecode(html);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

            // La hoja existe, está oculta en pantalla y el botón sigue ahí.
            Assert.Contains("id=\"fichaImpresion\"", html);
            Assert.Contains("class=\"ficha-impresion\"", html);
            Assert.Contains("id=\"btnImprimir\"", html);

            // Encabezado con los datos de la empresa.
            Assert.Contains("class=\"ficha-empresa\"", html);
            Assert.Contains("Hospital Bendaña", texto);
            Assert.Contains("ficha-empresa-nombre", html);

            // Las cinco secciones de la ficha.
            Assert.Contains("Ficha de activo", texto);
            Assert.Contains("Identificación", texto);
            Assert.Contains("Clasificación", texto);
            Assert.Contains("Factura", texto);
            Assert.Contains("Imágenes", texto);
            Assert.Contains("Código de barras", texto);

            // Cada dato se sincroniza desde el formulario por data-campo.
            Assert.Contains("data-campo=\"Codigo\"", html);
            Assert.Contains("data-campo=\"DescripcionEquipo\"", html);
            Assert.Contains("data-campo=\"CentroCostosDepartamento\"", html);
            Assert.Contains("data-campo=\"Responsable\"", html);
            Assert.Contains("data-campo=\"NumeroFactura\"", html);

            // Pie con las dos líneas de firma.
            Assert.Contains("Elaborado por", texto);
            Assert.Contains("Revisado por", texto);
            Assert.DoesNotContain("Vo.Bo.", texto);

            // Contenedores que rellena activos.js al imprimir.
            Assert.Contains("id=\"fichaImagenes\"", html);
            Assert.Contains("id=\"fichaBarra\"", html);
            Assert.Contains("id=\"fichaFechaImpresion\"", html);
            Assert.Contains("id=\"fichaFechaPie\"", html);

            // El encabezado anterior ya no existe.
            Assert.DoesNotContain("print-header", html);
        }
    }

    [Fact]
    public async Task Ficha_de_impresion_muestra_los_datos_guardados_del_activo()
    {
        await IniciarSesionComoAdministradorAsync();

        var html = await (await Client.GetAsync("/Activos/Editar?codigo=371")).Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        var ficha = texto.IndexOf("id=\"fichaImpresion\"", StringComparison.Ordinal);
        Assert.True(ficha >= 0, "No se encontró la ficha de impresión.");

        var cuerpoFicha = texto[ficha..];

        // Los valores del activo de prueba quedan sembrados en la ficha.
        Assert.Contains("Monitor de signos vitales", cuerpoFicha);
        Assert.Contains("Enfermería", cuerpoFicha);
        Assert.Contains("00371", cuerpoFicha);
    }

    [Fact]
    public async Task Ficha_de_impresion_muestra_el_logo_configurado()
    {
        await IniciarSesionComoAdministradorAsync();

        var logoConfigurado = "uploads/logos/prueba-logo.png";

        await ConsultarDbAsync(async db =>
        {
            var configuracion = await db.ConfiguracionesGenerales.SingleAsync();
            configuracion.LogoPath = logoConfigurado;
            await db.SaveChangesAsync();
            return true;
        });

        using (var alcance = Factory.Services.CreateScope())
        {
            alcance.ServiceProvider
                .GetRequiredService<IConfiguracionService>()
                .InvalidarCache();
        }

        var html = await (await Client.GetAsync("/Activos/Crear")).Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Contains("class=\"ficha-logo\"", html);
        Assert.Contains($"/{logoConfigurado}", html);
        Assert.Contains("Logo de Hospital Bendaña", texto);
    }

    [Theory]
    [InlineData("IntelliVue", "371", "Cama hospitalaria eléctrica")]
    [InlineData("PH-2024-001", "371", "Cama hospitalaria eléctrica")]
    [InlineData("Welch Allyn", "375", "Monitor de signos vitales")]
    [InlineData("Farmacia", "374", "Monitor de signos vitales")]
    [InlineData("371", "371", "Cama hospitalaria eléctrica")]
    public async Task Busqueda_por_modelo_serie_marca_departamento_y_codigo_filtra_activos(
        string termino,
        string codigoEsperado,
        string descripcionExcluida)
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync($"/Activos?Busqueda={Uri.EscapeDataString(termino)}");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(codigoEsperado, texto);
        Assert.DoesNotContain(descripcionExcluida, texto);
    }

    [Fact]
    public async Task Codigo_de_barras_devuelve_svg_y_rechaza_codigo_invalido()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/CodigoBarra?codigo=00371");
        var svg = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("image/svg+xml", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<svg", svg, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("00371", svg);

        var invalido = await Client.GetAsync("/Activos/CodigoBarra?codigo=0037%2410");

        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }

    [Fact]
    public async Task Crear_con_datos_invalidos_muestra_errores_de_validacion()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Activos/Crear",
            new Dictionary<string, string?>
            {
                ["Activo.Codigo"] = string.Empty,
                ["Activo.CodigoInventario"] = string.Empty,
                ["Activo.DescripcionEquipo"] = string.Empty,
                ["Activo.CentroCostosDepartamento"] = string.Empty,
                ["Activo.Ubicacion"] = string.Empty,
                ["Activo.Marca"] = string.Empty,
                ["Activo.Estado"] = string.Empty,
                ["Activo.Linea"] = string.Empty,
                ["Activo.Tipo"] = string.Empty,
                ["Activo.Responsable"] = string.Empty,
                ["Activo.NumeroFactura"] = string.Empty,
                ["Activo.FechaFactura"] = "2099-12-31",
                ["Activo.NombreProveedor"] = string.Empty
            },
            "/Activos/Crear");

        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Debe subir al menos una imagen (máximo 5).", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("El código es obligatorio.", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("La fecha de factura no puede ser posterior a hoy.", texto, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Crear_con_datos_validos_e_imagen_se_guarda_en_la_base()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostMultipartAsync(
            "/Activos/Crear",
            CamposActivoValidos(),
            "/Activos/Crear");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var destino = respuesta.Headers.Location?.OriginalString ?? "/Activos";
        var listado = await Client.GetAsync(destino);
        var texto = WebUtility.HtmlDecode(await listado.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.Contains("se creó correctamente", texto, StringComparison.OrdinalIgnoreCase);

        // El activo nuevo (383) queda después de los 12 sembrados; se localiza con el buscador.
        var buscado = await Client.GetAsync("/Activos?Busqueda=383");
        var htmlBusqueda = await buscado.Content.ReadAsStringAsync();
        var textoBusqueda = WebUtility.HtmlDecode(htmlBusqueda);

        Assert.Equal(HttpStatusCode.OK, buscado.StatusCode);
        Assert.Contains("Equipo de prueba", textoBusqueda);
    }

    [Fact]
    public async Task Editar_con_datos_validos_persite_los_cambios()
    {
        await IniciarSesionComoAdministradorAsync();

        var campos = CamposActivoValidos();
        campos["Activo.Codigo"] = "371";
        campos["Activo.CodigoInventario"] = "00371";
        campos["Activo.DescripcionEquipo"] = "Monitor de signos vitales v2";

        var respuesta = await PostMultipartAsync(
            "/Activos/Editar?codigo=371",
            campos,
            "/Activos/Editar?codigo=371");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var destino = respuesta.Headers.Location?.OriginalString ?? "/Activos";
        var listado = await Client.GetAsync(destino);
        var texto = WebUtility.HtmlDecode(await listado.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
        Assert.Contains("se guardaron correctamente", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Monitor de signos vitales v2", texto);
    }

    [Fact]
    public async Task Detalle_muestra_el_resumen_y_el_historial_de_depreciacion()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/Detalle?codigo=371");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Detalle del activo", texto);
        Assert.Contains("Monitor de signos vitales", texto);
        Assert.Contains("Historial de depreciación", texto);
        Assert.Contains(
            "todavía no tiene cálculos de depreciación",
            texto,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Detalle_muestra_el_departamento_con_su_cuenta_y_unidad_en_uno()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/Detalle?codigo=371");
        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // La etiqueta ya no es "Centro de costos / Departamento".
        Assert.DoesNotContain("Centro de costos / Departamento", texto);
        Assert.Contains("Cuenta / Departamento", texto);

        // El activo de prueba pertenece a Enfermería (cuenta 101-02 en el seed).
        Assert.Contains("101-02 / Enfermería", texto);

        // Unidad es siempre 1.
        Assert.Contains("Unidad", texto);
    }

    [Fact]
    public async Task Formulario_muestra_el_selector_de_departamento_con_cuenta_y_unidad_fija()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/Editar?codigo=371");
        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // Etiqueta nueva y opción con la cuenta junto al nombre.
        Assert.Contains("Cuenta / Departamento", texto);
        Assert.Contains("101-02 / Enfermería", texto);
        Assert.Contains("data-cuenta=\"101-02\"", texto);

        // Unidad: oculto con valor 1 para el POST y visible solo lectura.
        Assert.Contains("name=\"Activo.Unidad\"", texto);
        Assert.Contains("value=\"1\"", texto);

        // La hoja de impresión también usa la etiqueta nueva y Unidad en 1.
        var ficha = texto.IndexOf("id=\"fichaImpresion\"", StringComparison.Ordinal);
        Assert.True(ficha >= 0, "No se encontró la ficha de impresión.");
        var cuerpoFicha = texto[ficha..];

        Assert.Contains("Cuenta / Departamento", cuerpoFicha);
        Assert.Contains("101-02 / Enfermería", cuerpoFicha);
        Assert.Contains("Unidad", cuerpoFicha);
        Assert.Contains("1", cuerpoFicha);
    }

    [Fact]
    public async Task Reporte_muestra_el_departamento_con_su_cuenta_y_unidad_en_uno()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/Reporte?codigo=371");
        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        Assert.DoesNotContain("Centro de costos / Departamento", texto);
        Assert.Contains("Cuenta / Departamento", texto);
        Assert.Contains("101-02 / Enfermería", texto);

        // Unidad en la ficha del reporte: siempre 1.
        var identificacion = texto.IndexOf(
            ">Identificación<",
            StringComparison.Ordinal);
        Assert.True(identificacion >= 0, "No se encontró la sección Identificación.");
        var seccion = texto[identificacion..];

        Assert.Contains("Unidad", seccion);
        Assert.Contains(">1<", seccion);
    }

    [Fact]
    public async Task Detalle_muestra_las_imagenes_subidas_y_el_estado_vacio()
    {
        await IniciarSesionComoAdministradorAsync();

        // Se crea un activo con una imagen: su detalle debe mostrarla.
        var campos = CamposActivoValidos();
        var codigo = campos["Activo.Codigo"] ?? "383";

        var creacion = await PostMultipartAsync(
            "/Activos/Crear",
            campos,
            "/Activos/Crear",
            cantidadImagenes: 1);

        Assert.Equal(HttpStatusCode.Redirect, creacion.StatusCode);

        var respuesta = await Client.GetAsync($"/Activos/Detalle?codigo={codigo}");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Imágenes", texto, StringComparison.Ordinal);
        Assert.Contains("Activos/Imagen?ruta=", html, StringComparison.Ordinal);
        Assert.Contains("visorImagen", texto, StringComparison.Ordinal);

        // El visor muestra el código y el nombre del equipo en su título.
        Assert.Contains($"data-titulo=\"{codigo} · ", texto, StringComparison.Ordinal);

        // Un activo sin imágenes muestra el mensaje correspondiente.
        var sinImagenes = await Client.GetAsync("/Activos/Detalle?codigo=371");
        var htmlSinImagenes = WebUtility.HtmlDecode(await sinImagenes.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, sinImagenes.StatusCode);
        Assert.Contains(
            "todavía no tiene imágenes",
            htmlSinImagenes,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Detalle_con_codigo_inexistente_redirige_al_listado()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/Detalle?codigo=999");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Activos",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Reporte_muestra_la_ficha_imprimible_con_secciones_y_boton()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/Reporte?codigo=371");
        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // Encabezado con los datos de la empresa y las cinco secciones.
        Assert.Contains("class=\"ficha-empresa\"", html);
        Assert.Contains("Hospital Bendaña", texto);
        Assert.Contains("Ficha de activo", texto);
        Assert.Contains("Identificación", texto);
        Assert.Contains("Clasificación", texto);
        Assert.Contains("Factura", texto);
        Assert.Contains("Imágenes", texto);
        Assert.Contains("Código de barras", texto);

        // Los datos del activo de prueba.
        Assert.Contains("00371", texto);
        Assert.Contains("Enfermería", texto);

        // Pie con las dos líneas de firma.
        Assert.Contains("Elaborado por", texto);
        Assert.Contains("Revisado por", texto);
        Assert.DoesNotContain("Vo.Bo.", texto);

        // Botón de impresión y enlace de vuelta al detalle; sin el
        // formulario ni la hoja oculta de la vista de edición.
        Assert.Contains("window.print()", html);
        Assert.Contains("/Activos/Detalle?codigo=371", html);
        Assert.DoesNotContain("id=\"formActivo\"", html);
        Assert.DoesNotContain("id=\"fichaImpresion\"", html);
    }

    [Fact]
    public async Task Reporte_con_codigo_inexistente_redirige_al_listado()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Activos/Reporte?codigo=999");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Activos",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Crear_con_mas_de_cinco_imagenes_muestra_error()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostMultipartAsync(
            "/Activos/Crear",
            CamposActivoValidos(),
            "/Activos/Crear",
            cantidadImagenes: 6);

        var html = await respuesta.Content.ReadAsStringAsync();
        var texto = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Puede subir hasta 5 imágenes.", texto, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Crear_con_factura_pdf_la_guarda_y_se_puede_abrir()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostMultipartAsync(
            "/Activos/Crear",
            CamposActivoValidos(),
            "/Activos/Crear",
            factura: ("factura-fac-2024-001.pdf", PdfDePrueba()));

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        // El formulario de edición ofrece abrir la factura y quitarla.
        var editar = await Client.GetAsync("/Activos/Editar?codigo=383");
        var htmlEditar = await editar.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Contains("name=\"FacturaPdf\"", htmlEditar);
        Assert.Contains("Abrir factura actual", htmlEditar);
        Assert.Contains("name=\"FacturaPdfQuitar\"", htmlEditar);

        // El detalle también enlaza al PDF.
        var detalle = await Client.GetAsync("/Activos/Detalle?codigo=383");
        var htmlDetalle = await detalle.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, detalle.StatusCode);
        Assert.Contains("Abrir factura", htmlDetalle);

        var enlace = Regex.Match(
            htmlDetalle,
            "href=\"([^\"]*Activos/Factura[^\"]*)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(enlace.Success, "No se encontró el enlace a la factura.");

        // El archivo se sirve con el tipo de contenido de un PDF.
        var factura = await Client.GetAsync(WebUtility.HtmlDecode(enlace.Groups[1].Value));

        Assert.Equal(HttpStatusCode.OK, factura.StatusCode);
        Assert.Equal("application/pdf", factura.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Crear_con_archivo_que_no_es_pdf_muestra_error()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostMultipartAsync(
            "/Activos/Crear",
            CamposActivoValidos(),
            "/Activos/Crear",
            factura: ("notas.txt", "esto no es un archivo PDF"u8.ToArray()));

        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(
            "Formato no permitido. La factura debe ser un archivo PDF.",
            texto,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Crear_con_pdf_falso_muestra_error()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostMultipartAsync(
            "/Activos/Crear",
            CamposActivoValidos(),
            "/Activos/Crear",
            factura: ("factura.pdf", "esto no es un archivo PDF"u8.ToArray()));

        var texto = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(
            "El archivo no parece un PDF válido.",
            texto,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Editar_puede_quitar_imagenes_marcadas()
    {
        await IniciarSesionComoAdministradorAsync();

        var creacion = await PostMultipartAsync(
            "/Activos/Crear",
            CamposActivoValidos(),
            "/Activos/Crear",
            cantidadImagenes: 2);

        Assert.Equal(HttpStatusCode.Redirect, creacion.StatusCode);

        var editar = await Client.GetAsync("/Activos/Editar?codigo=383");
        var html = await editar.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Equal(2, Regex.Matches(html, "name=\"ImagenesQuitar\"").Count);

        var quitar = Regex.Match(
            html,
            "<input[^>]*name=\"ImagenesQuitar\"[^>]*value=\"([^\"]*)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(quitar.Success, "No se encontró la casilla Quitar de las imágenes.");

        var campos = CamposActivoValidos();
        campos["ImagenesQuitar"] = WebUtility.HtmlDecode(quitar.Groups[1].Value);

        var respuesta = await PostMultipartAsync(
            "/Activos/Editar?codigo=383",
            campos,
            "/Activos/Editar?codigo=383",
            cantidadImagenes: 0);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var despues = await Client.GetAsync("/Activos/Editar?codigo=383");
        var htmlDespues = await despues.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, despues.StatusCode);
        Assert.Single(Regex.Matches(htmlDespues, "name=\"ImagenesQuitar\""));
    }

    [Fact]
    public async Task Editar_no_requiere_imagenes()
    {
        await IniciarSesionComoAdministradorAsync();

        var creacion = await PostMultipartAsync(
            "/Activos/Crear",
            CamposActivoValidos(),
            "/Activos/Crear",
            cantidadImagenes: 1);

        Assert.Equal(HttpStatusCode.Redirect, creacion.StatusCode);

        // Se puede quitar la única imagen que tenía el activo.
        var editar = await Client.GetAsync("/Activos/Editar?codigo=383");
        var html = await editar.Content.ReadAsStringAsync();

        var quitar = Regex.Match(
            html,
            "<input[^>]*name=\"ImagenesQuitar\"[^>]*value=\"([^\"]*)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(quitar.Success, "No se encontró la casilla Quitar de las imágenes.");

        var campos = CamposActivoValidos();
        campos["ImagenesQuitar"] = WebUtility.HtmlDecode(quitar.Groups[1].Value);

        var sinImagen = await PostMultipartAsync(
            "/Activos/Editar?codigo=383",
            campos,
            "/Activos/Editar?codigo=383",
            cantidadImagenes: 0);

        Assert.Equal(HttpStatusCode.Redirect, sinImagen.StatusCode);

        // Y se puede guardar de nuevo sin subir ninguna.
        var otraVez = await PostMultipartAsync(
            "/Activos/Editar?codigo=383",
            CamposActivoValidos(),
            "/Activos/Editar?codigo=383",
            cantidadImagenes: 0);

        Assert.Equal(HttpStatusCode.Redirect, otraVez.StatusCode);

        var despues = await Client.GetAsync("/Activos/Editar?codigo=383");
        var htmlDespues = await despues.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, despues.StatusCode);
        Assert.DoesNotContain("name=\"ImagenesQuitar\"", htmlDespues);

        // En edición el campo ya no aparece como obligatorio.
        Assert.True(
            Regex.IsMatch(
                htmlDespues,
                "<label for=\"Imagenes\"[^>]*>\\s*Imágenes\\s*</label>",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            "El campo de imágenes sigue marcado como obligatorio al editar.");
    }

    private static Dictionary<string, string?> CamposActivoValidos() => new()
    {
        ["Activo.Codigo"] = "383",
        ["Activo.CodigoInventario"] = "00383",
        ["Activo.DescripcionEquipo"] = "Equipo de prueba",
        ["Activo.CentroCostosDepartamento"] = "Enfermería",
        ["Activo.Ubicacion"] = "Piso 1",
        ["Activo.Marca"] = "Philips",
        ["Activo.Estado"] = "Usado",
        ["Activo.Linea"] = "Mobiliario y equipo médico",
        ["Activo.Tipo"] = "Propio",
        ["Activo.Responsable"] = "María López"
    };

    private async Task IniciarSesionComoAdministradorAsync()
    {
        var email = "admin.activos@hospitalbendana.com";
        var usuario = await CrearUsuarioAsync(
            email,
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await IniciarSesionAsync(usuario.Email!, "Clave123!");
    }

    private async Task<HttpResponseMessage> PostMultipartAsync(
        string ruta,
        IEnumerable<KeyValuePair<string, string?>> campos,
        string? rutaToken = null,
        int cantidadImagenes = 1,
        (string Nombre, byte[] Contenido)? factura = null)
    {
        var token = await ObtenerTokenAntiforgeryAsync(rutaToken ?? ruta);

        using var formulario = new MultipartFormDataContent();

        foreach (var campo in campos.Where(campo => campo.Value is not null))
        {
            formulario.Add(new StringContent(campo.Value!), campo.Key);
        }

        formulario.Add(new StringContent(token), "__RequestVerificationToken");

        var contenido = new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x00
        };

        for (var indice = 0; indice < cantidadImagenes; indice++)
        {
            var archivo = new ByteArrayContent(contenido);
            archivo.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            formulario.Add(archivo, "Imagenes", $"activo-{indice + 1}.png");
        }

        if (factura is { } dato)
        {
            var archivoFactura = new ByteArrayContent(dato.Contenido);
            archivoFactura.Headers.ContentType = new MediaTypeHeaderValue(
                dato.Nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                    ? "application/pdf"
                    : "text/plain");
            formulario.Add(archivoFactura, "FacturaPdf", dato.Nombre);
        }

        return await Client.PostAsync(ruta, formulario);
    }

    private static byte[] PdfDePrueba() =>
        "%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\ntrailer\n<< >>\n%%EOF\n"u8.ToArray();

    private static string ObtenerValorInput(string html, string nombre)
    {
        var input = Regex.Match(
            html,
            $@"<input[^>]*name=""{Regex.Escape(nombre)}""[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Value;

        return Regex.Match(
            input,
            @"value=""([^""]*)""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Groups[1].Value;
    }
}
