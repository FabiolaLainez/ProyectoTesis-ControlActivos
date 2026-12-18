# Control de cambios y decisiones

Registro histórico de lo que se realiza en cada sesión de OpenCode: funcionalidades
nuevas, corrección de bugs, refactorizaciones, cambios de configuración y las
decisiones técnicas adoptadas con su justificación.

---

## Cómo usar este documento

- **Una entrada principal por sesión de OpenCode**, con un sub-bloque por cada
  funcionalidad, bug o tarea dentro de ella.
- Registrar la entrada **al terminar la sesión** (o al cerrar cada tarea si la sesión
  es larga). Si algo queda a medias, marcarlo como **En curso** o **Pendiente**.
- **Insertar cada nueva entrada en la parte superior** de la sección
  *Registro de cambios* (lo más reciente primero).
- Incluir siempre el resultado de la verificación: `dotnet build`, `dotnet test` y
  `dotnet format` (0 advertencias / 0 errores).
- **Nunca** registrar contraseñas, tokens, claves SMTP ni cadenas de conexión reales.
- Si una decisión cambia algo ya documentado en `AGENTS.md`, actualizar también ese
  archivo en la misma sesión.
- Sugerir el `commit` cuando exista; si los cambios aún no están commiteados,
  indicarlo.

---

## Plantilla de entrada

```markdown
### [AAAA-MM-DD] Sesión — Título breve
**Tipo:** Funcionalidad | Bug | Mejora | Refactor | Documentación | Configuración
**Estado:** Completado | En curso | Pendiente
**Commit:** `sha` o "sin commit"

**Objetivo**
- Qué se pidió y por qué.

**Subtareas**
1. Qué se hizo — archivos creados/modificados (`ruta`).
2. ...

**Decisiones**
- Decisión técnica tomada y su justificación.

**Verificación**
- `dotnet build` → resultado
- `dotnet test` → resultado (nº de pruebas)
- `dotnet format --verify-no-changes` → resultado

**Notas / pendientes**
- Lo que queda por hacer o requiere decisión del usuario.
```

---

## Registro de cambios

> Las nuevas entradas se insertan aquí, en la parte superior.

### [2026-12-18] Sesión — Correcciones de Fase 1: correos sin valores hardcodeados
**Tipo:** Mejora + Bug
**Estado:** Completado
**Commit:** sin commit (cambios en working tree)

**Objetivo**
- Eliminar los correos escritos en el código y sustituirlos por **validación de
  arranque**: si falta la configuración, la app falla en el primer segundo con un
  mensaje claro, en vez de usar silenciosamente un valor inventado.

**Subtareas**
1. `Configuration/EmailOptions.cs`: `Remitente` ya no tiene el default
   `no-responder@hospitalbendana.com` (queda vacío y documentado como obligatorio).
2. `Data/DbSeeder.cs`: se quitó `?? "admin@hospitalbendana.com"`; si falta
   `Seed:AdminEmail` lanza `InvalidOperationException` con mensaje en español.
3. `Program.cs`: validación de arranque justo después de `builder.Build()` —
   exige `Email:Remitente` y `Seed:AdminEmail` no vacíos antes del pipeline y del
   seed (aquí `app.Configuration` ya incluye los aportes de la fábrica de pruebas).
4. Placeholders de las 5 vistas de cuentas (Login, Primer acceso, Recuperar y
   Reactivar contraseña, Crear usuario) → `usuario@correo.com`.
5. Prueba nueva `ConfiguracionObligatoriaTests` (2 casos): con cada clave vacía,
   `CreateClient()` lanza la excepción que nombra la clave.
6. Documentación: `AGENTS.md` — sección «Claves obligatorias de correo».

**Decisiones**
- **Validar después de `builder.Build()`**: es el primer punto donde la
  configuración está completa (incluidos los aportes de `WebApplicationFactory`);
  sigue ocurriendo antes de atender peticiones y antes del seed.
- **`ValorPorDefecto` de `OpcionesDominiosCorreo` se conserva** (decisión del
  usuario): es la red de seguridad de la lista blanca; sin él, una clave borrada
  bloquearía el login de todos. El valor real vive en `appsettings.json`.
- `Seed:AdminPassword` mantiene su respaldo documentado (`Admin123!`): no es un
  correo y está fuera del alcance de este cambio.
- El SMTP sigue protegido además por la validación de `Email:Host` ya existente
  en `EmailSender`.

**Verificación**
- `dotnet build AssetManager.slnx` → 0 advertencias / 0 errores.
- `dotnet test AssetManager.slnx` → 280 pruebas en verde (152 unitarias + 128 integración).
- `dotnet format --verify-no-changes --no-restore` → sin cambios pendientes.
- La app estaba corriendo (PID 17540) y hubo que cerrarla para compilar (autorizado
  por el usuario).

**Notas / pendientes**
- Los placeholders de **Notificaciones → Configuración**
  (`jefe.enfermeria@hospitalbendana.com`, `encargado.af@hospitalbendana.com`) siguen
  como ejemplos institucionales: pendiente de decisión del usuario.
- Sigue en pie el pendiente de la entrada anterior: prefijo de ModelState en
  `Activos`, `Depreciación` y `Roles`.

---

### [2026-12-17] Sesión — Correcciones de Fase 1: dominios de correo en el Login
**Tipo:** Funcionalidad + Bug
**Estado:** Completado
**Commit:** sin commit (cambios en working tree)

**Objetivo**
- El inicio de sesión (y el resto de formularios de cuentas) debe aceptar **varios
  dominios** de correo, no solo `hospitalbendana.com`: además del institucional se
  consideran `gmail.com` y `outlook.com`, con una lista blanca configurable.

**Subtareas**
1. `appsettings.json`: nueva clave `Seguridad:DominiosCorreoPermitidos`
   (`hospitalbendana.com;gmail.com;outlook.com`, separados por `;` o `,`).
2. `Application/Common/OpcionesDominiosCorreo.cs` (nuevo): opciones fuertemente
   tipadas con la lista, valor por defecto si la clave queda vacía y
   `DominioPermitido(correo)` (comparación sin mayúsculas/minúsculas; los correos
   sin `@` se dejan a `EmailAddress()` para no duplicar mensajes).
3. `Application/Validators/ReglasCorreo.cs` (nuevo): extensión
   `.DominioPermitido(opciones)` con el mensaje «El dominio del correo no está
   permitido. Dominios aceptados: …».
4. Regla aplicada en los 8 validadores de cuentas: `LoginValidator`,
   `RecuperarPasswordValidator`, `ResetPasswordValidator`,
   `SolicitarReactivacionValidator`, `ReactivarCuentaValidator`,
   `PrimerAccesoValidator`, `UsuarioCrearValidator` y `UsuarioEditarValidator`.
5. `Program.cs`: `Configure<OpcionesDominiosCorreo>` a partir de la configuración;
   `AssetManager.Application.csproj` referencia `Microsoft.Extensions.Options` 10.0.16.
6. **Bug encontrado y corregido**: en `/Usuarios/Crear` los errores de FluentValidation
   se guardaban con clave `Email`, pero la vista anida el DTO bajo `Usuario.`
   (`asp-validation-for="Usuario.Email"`), así que **ningún mensaje de validación se
   mostraba**. `ValidacionExtensions.ValidarAsync` ahora acepta un `prefijo` y
   `UsuariosController.Crear` usa `prefijo: "Usuario"`.
7. Pruebas: `DominiosCorreoValidatorTests` (7 casos unitarios: dominios permitidos,
   rechazados, configuración vacía/personalizada, sin `@` y creación de usuario),
   2 de integración en `LoginTests` (login con `gmail.com` aceptado y `yahoo.com`
   rechazado) y 1 en `UsuariosIntegrationTests` (alta con dominio no permitido).
8. Documentación: `AGENTS.md` (clave nueva, regla de dominios y cobertura de pruebas).

**Decisiones**
- **Lista blanca configurable en `appsettings.json`** y no fija en código: ampliar
  dominios no exige recompilar; un valor vacío vuelve a los tres por defecto.
- **La regla vive en los validadores** (todas las pantallas de cuentas), no solo en
  el Login, para que crear un usuario con un dominio no permitido falle antes de
  llegar a la base de datos.
- Los correos sin `@` **no** producen el mensaje de dominios: el formato lo reporta
  `EmailAddress()`, evitando dos errores para el mismo campo.
- Se corrigió el bug del prefijo en `/Usuarios/Crear` porque sin él el nuevo mensaje
  (y todos los existentes) quedaban invisibles en esa pantalla.

**Verificación**
- `dotnet build AssetManager.slnx` → 0 advertencias / 0 errores.
- `dotnet test AssetManager.slnx` → 278 pruebas en verde (152 unitarias + 126 integración).
- `dotnet format --verify-no-changes --no-restore` → sin cambios pendientes.

**Notas / pendientes**
- Mismo patrón de prefijo ausente en `ActivosController` (`Activo.`),
  `DepreciacionController` (`Depreciacion.`) y `RolesController` (`Rol.`): sus
  mensajes de FluentValidation tampoco llegan al campo (los DataAnnotations
  duplicados sí se ven vía `data-val-*`). Pendiente de decisión del usuario.

---

### [2026-12-15] Sesión — Invertir orden de Cuenta/Departamento en la ficha
**Tipo:** Mejora
**Estado:** Completado
**Commit:** sin commit (cambios en working tree)

**Objetivo**
- Cambiar el formato de la etiqueta y el valor: ahora primero va la **cuenta**
  y después el **departamento** («101-02 / Enfermería» en lugar de
  «Enfermería / 101-02»).

**Subtareas**
1. `Views/Activos/_FormularioActivo.cshtml`: etiqueta del selector →
   «Cuenta / Departamento»; opciones del selector muestran
   `{cuenta} / {nombre}`; helper `ConCuenta` invierte el orden; etiqueta de
   la hoja de impresión → «Cuenta / Departamento».
2. `Views/Activos/Reporte.cshtml` y `Views/Activos/Detalle.cshtml`: etiqueta
   y valor combinado con la cuenta primero.
3. `ActivoDtos.cs`: `[Display(Name = "Cuenta / Departamento")]`.
4. `activos.js`: al sincronizar la ficha impresa arma `cuenta + ' / ' + valor`.
5. `IActivoService.cs`: comentario del ejemplo actualizado.
6. Pruebas: 4 aserciones en `ActivosIntegrationTests` actualizadas
   («Cuenta / Departamento» y «101-02 / Enfermería»).

**Decisiones**
- El `value` del select sigue siendo solo el nombre del departamento (dato
  guardado en BD sin cambios); la cuenta solo se muestra, no se persiste.
- Los departamentos sin cuenta se muestran solo con el nombre (sin « / »).

**Verificación**
- `dotnet build AssetManager.slnx` → 0 advertencias, 0 errores
- `dotnet test AssetManager.slnx` → 142 unitarias + 123 integración, 0 fallos
- `dotnet format --verify-no-changes` → sin cambios pendientes

**Notas / pendientes**
- La app estaba corriendo (PID 3276) y hubo que cerrarla para compilar.
- Persiste sin resolver la consulta del usuario sobre la **línea de firmas**
  que no aparece al imprimir: se verificó con 3 simulaciones en navegador
  (aislada, con CSS real y en modo impresión) y las líneas sí se dibujan;
  se pidió captura al usuario para comparar con la página real.

---

### [2026-12-15] Sesión — Mejoras a la ficha de impresión de activos
**Tipo:** Funcionalidad / Mejora
**Estado:** Completado
**Commit:** sin commit (cambios en working tree)

**Objetivo**
- Ajustes solicitados en la ficha del activo: descripción y proveedor más
  a la izquierda, Unidad siempre 1 en todo el sistema, y el campo
  «Centro de costos / Departamento» pasa a «Departamento / Cuenta» mostrando
  nombre y cuenta del catálogo (impresión, Detalle y formulario).

**Subtareas**
1. **Unidad = 1 en todo el sistema**:
   - `ActivoService.Aplicar` fuerza `activo.Unidad = "1"` al crear/actualizar;
     `Mapear` también devuelve "1" al leer (registros antiguos muestran 1 sin
     migración de datos).
   - `_FormularioActivo.cshtml`: input oculto `name="Activo.Unidad" value="1"`
     (sin `asp-for` para que el tag helper no lo sustituya) + campo visible
     readonly con ayuda «el valor es siempre 1».
   - Hoja de impresión: `Unidad` hardcodeado a `1`.
2. **Departamento / Cuenta** (etiqueta y valor en las 3 pantallas):
   - `CatalogosActivosDto` + `ActivoFormViewModel`: nuevo
     `CuentasDepartamentos` (nombre → cuenta); `ActivoService.ObtenerCatalogosAsync`
     lo puebla.
   - Nuevo `IActivoService.ObtenerCuentaDepartamentoAsync(nombre)` para Detalle
     y Reporte (una sola consulta).
   - `ActivoDetalleViewModel` y `ActivoReporteViewModel`: propiedad
     `CuentaDepartamento`; controlador la llena en `Detalle` y `Reporte`.
   - Vistas: etiqueta «Departamento / Cuenta» con valor «Enfermería / 101-02»
     en formulario (selector con `data-cuenta` por opción), Detalle, Reporte y
     hoja de impresión (helper local `ConCuenta`).
   - `activos.js`: al sincronizar la ficha, agrega la cuenta de la opción
     elegida al departamento (el `value` del select solo tiene el nombre).
   - `ActivoDtos` y `ActivoValidator`: etiquetas/mensajes de «centro de costos»
     → «departamento».
3. **Descripción y proveedor a la izquierda → todos los valores alineados**
   (ajustes sucesivos según retroalimentación del usuario):
   - Iteración 1: `.ficha-campo-ancho` de 42% → 25% la columna de la etiqueta.
   - Iteración 2: 25% → 20% («que esté más a la izquierda»).
   - Iteración 3 (final): `.ficha-campos` pasa de **2 columnas a 1 campo por
     fila** y `.ficha-campo` usa **21%** de etiqueta (equivale al 42% de media
     columna anterior). Así TODOS los valores —descripción, proveedor,
     departamento y los que iban en la columna derecha (código de inventario,
     ubicación, serie)— arrancan en la misma línea vertical; con 2 por fila
     los de la derecha empezaban a ~71% y no se podían alinear.
   - `.ficha-campo-ancho` queda como `grid-column: 1/-1` sin plantilla propia
     (hereda las 21%). Afecta también a los reportes de depreciación (misma
     clase/rejilla).
   - Iteración 4 («que quepa en una sola página»): compactación general de
     `impresion.css` — logo 3.4→2.8rem, márgenes de sección 0.7→0.45rem,
     filas 0.25rem→0.12rem de gap y 0.1→0.04rem de padding, imágenes
     6.5→4rem de alto (máx. 6rem de ancho), código de barras 3→2.2rem y pie
     (margen 1.25→0.8rem, firmas 2.5→1.5rem). Estimación: ~800px de alto
     contra ~1032px disponibles en A4 con márgenes de 1.2cm.
4. Pruebas: 3 nuevas en `ActivosIntegrationTests` — Detalle con
   «Enfermería / 101-02» y Unidad 1, formulario con selector + hoja de
   impresión, y Reporte con departamento/cuenta y Unidad 1.

**Decisiones**
- **Unidad sin migración de datos**: se fuerza al leer (`Mapear`) y al
  escribir (`Aplicar`), así los registros existentes muestran 1 sin crear una
  migración; el valor real en BD se normaliza solo al guardar.
- El input oculto de Unidad **no usa `asp-for`**: con `asp-for` el tag helper
  sustituye `value="1"` por el valor del modelo (vacío al crear), lo que
  dejaría la ficha impresa sin Unidad en un activo nuevo.
- **Una sola columna de cuenta** en catálogos: se agregó
  `CuentasDepartamentos` al DTO en lugar de cambiar el tipo de `Departamentos`
  (evita romper los selectores y sus pruebas).
- La clase `.ficha-campo-ancho` es compartida con los reportes de
  depreciación: el estrechamiento de la etiqueta aplica a todos (consistente).

**Verificación**
- `dotnet build AssetManager.slnx` → 0 advertencias, 0 errores
- `dotnet test AssetManager.slnx` → 142 unitarias + 123 integración, 0 fallos
- `dotnet format --verify-no-changes` → sin cambios pendientes

**Notas / pendientes**
- Sin commit aún; la app estaba corriendo (PID 8252) y hubo que cerrarla para
  compilar.

---

### [2026-12-15] Sesión — Retiro de la línea «Vo.Bo.» de las hojas de impresión
**Tipo:** Mejora
**Estado:** Completado
**Commit:** sin commit (cambios en working tree)

**Objetivo**
- Quitar la tercera línea de firma «Vo.Bo.» (Visto Bueno) del pie de las hojas
  imprimibles; el usuario indicó que no es necesaria.

**Subtareas**
1. `Views/Shared/_PieImpresion.cshtml`: se elimina el bloque de firma «Vo.Bo.»;
   quedan solo **Elaborado por** y **Revisado por**. Comentario del parcial
   actualizado a «dos líneas de firma».
2. `wwwroot/css/impresion.css`: `.ficha-firmas` pasa de `repeat(3, …)` a
   `repeat(2, …)` columnas para que las dos firmas ocupen el ancho completo.
3. Pruebas: en `ActivosIntegrationTests` (2) y `DepreciacionIntegrationTests` (1)
   las aserciones de «Vo.Bo.» se cambian a `Assert.DoesNotContain`, verificando
   que ya no aparezca.

**Decisiones**
- Afecta a **todas** las hojas imprimibles (ficha de activo, reporte de
  depreciación), ya que el pie es un parcial compartido — efecto deseado.

**Verificación**
- `dotnet build AssetManager.slnx` → 0 advertencias, 0 errores
- `dotnet test AssetManager.slnx` → 142 unitarias + 120 integración, 0 fallos
- `dotnet format --verify-no-changes` → sin cambios pendientes

**Notas / pendientes**
- Sin commit aún; la app estaba corriendo (PID 20448) y hubo que cerrarla para
  compilar.

---

### [2026-12-11] Sesión — Reporte imprimible desde el Detalle del activo
**Tipo:** Funcionalidad
**Estado:** Completado
**Commit:** sin commit (cambios en working tree)

**Objetivo**
- Poder imprimir la ficha técnica del activo desde la pantalla de **Detalle**;
  antes solo era posible entrando a **Editar** y pulsando «Imprimir».

**Subtareas**
1. `ActivosViewModels.cs`: nuevo `ActivoReporteViewModel` (activo + imágenes).
2. `ActivosController.cs`: nueva acción `Reporte(codigo)` — carga el activo y sus
   imágenes con `IActivoService`, redirige al listado si no existe; solo requiere
   el permiso de clase `Activos.Ver` (no muestra datos de depreciación, a
   diferencia de `Detalle` que exige `Configuracion.Ver`).
3. `Views/Activos/Reporte.cshtml` (nuevo): vista con `Layout = "_LayoutImpresion"`
   (patrón de `Depreciacion/Reporte.cshtml`): barra `no-print` con **Volver** al
   detalle y **Imprimir** (`window.print()`), cabecera/pie con parciales
   `_CabeceraImpresion`/`_PieImpresion`, y las cinco secciones de la ficha
   (Identificación, Clasificación, Factura, Imágenes, Código de barras) servidas
   desde el modelo. El código de barras se muestra solo si
   `CodigoBarraService.EsCodigoValido` lo acepta (evita un `img` roto con 400).
4. `Views/Activos/Detalle.cshtml`: botón **Imprimir** en el encabezado (enlace a
   `Reporte`), junto a Volver/Editar.
5. `ActivosIntegrationTests.cs`: 2 pruebas nuevas — el reporte muestra secciones,
   empresa, firmas, botón y datos del activo (y no el formulario ni la hoja
   oculta de edición); código inexistente redirige al listado.

**Decisiones**
- **Vista de reporte dedicada** en lugar de reutilizar la hoja oculta de la
  edición (opción elegida por el usuario): separa la página de detalle del
  reporte, evita depender de `activos.js` (que sale temprano si no hay
  `#formActivo`) y sigue el patrón ya existente de los reportes de depreciación.
- El reporte usa `_LayoutImpresion` (página limpia solo imprimible), no el layout
  de la aplicación.
- Permiso `Activos.Ver`: el reporte solo muestra datos generales del activo; no
  exige `Configuracion.Ver` como sí hace `Detalle` (por el historial de
  depreciación).

**Verificación**
- `dotnet build AssetManager.slnx` → 0 advertencias, 0 errores
- `dotnet test AssetManager.slnx` → 142 unitarias + 120 integración, 0 fallos
- `dotnet format --verify-no-changes` → sin cambios pendientes

**Notas / pendientes**
- Sin commit aún; la app estaba corriendo y hubo que cerrarla (PID 20920) para
  poder compilar.

---

### [2026-12-04] Sesión — Correcciones: cuenta de departamento, constancias de baja, depreciación, configuración de notificaciones y detalle con imágenes
**Tipo:** Funcionalidad / Bug / Mejora
**Estado:** Completado
**Commit:** `e5dae24`

**Objetivo**
- Corregir errores detectados en pruebas manuales y dar las funcionalidades
  pedidas durante la sesión: cuenta del departamento, retiro del botón
  Manuales, constancia de bajas consultable, sincronización de fechas de
  depreciación, módulo de configuración de notificaciones, imágenes en el
  detalle de activos y enlaces correctos en los correos.

**Subtareas**
1. **Cuenta de departamento** (antes «cuenta contable»): renombrado en DTO,
   entidad, servicio, controlador, vista y pruebas; migración
   `RenombrarCuentaDepartamento`; seed con cuentas `101-01`…`101-06` y
   relleno idempotente para departamentos ya existentes
   (`CatalogoDtos.cs`, `Departamento.cs`, `CatalogoService.cs`,
   `Indice.cshtml`, `DbSeeder.cs`).
2. **Botón «Manuales» eliminado** (no tenía funcionalidad): acción
   `Manuales()`, vista `Manuales.cshtml`, `ManualActivoViewModel`, el campo
   `IWebHostEnvironment` del controlador y2 pruebas ajustadas.
3. **Constancia de bajas en Notificaciones**: nuevo tipo `Baja` con estados
   `Sin correo` y `Ejecutada`; `FechaFinVidaUtil` anulable (migración
   `NotificacionFechaFinVidaUtilAnulable`); `RegistrarConstanciaBajaAsync`
   al dar de baja desde el catálogo (alta y edición); backfill en el seed
   que creó las constancias de los activos **371** y **382**; detalle
   condicional (sin «Reenviar correo» ni «Mensaje enviado»); la constancia
   registra los destinatarios configurados (jefes + encargado AF) sin enviar
   nada.
4. **Depreciación**: al elegir la fecha de adquisición se copia como fecha
   de inicio de depreciación (y recalcula vida útil y anual) en
   `depreciacion.js`; textos de ayuda actualizados.
5. **Configuración de notificaciones**: nueva pantalla
   `/Notificaciones/Configuracion` (`NotificacionConfiguracionDto` +
   `NotificacionConfiguracionDtoValidator`) con años de vida útil y las dos
   listas de correos; eliminados de `ConfiguracionGeneralDto`, de
   `ConfiguracionValidator` y de la vista de Configuración general (si solo
   se ocultaban, el binder habría borrado los valores); permisos
   `Notificaciones.Ver`/`Notificaciones.Editar`.
6. **Bug — Detalle de activo sin imágenes**: la pantalla nunca pintaba las
   fotos; ahora `DetalleActivoDto`, `DetalleActivoHandler` y la vista cargan
   y muestran la tarjeta «Imágenes» con miniaturas (clic = tamaño completo)
   y mensaje cuando no hay.
7. **Bug — enlace de los correos con el puerto equivocado**:
   `UrlAutorizacion()` ahora usa el host/scheme de la petición cuando el
   correo nace de una acción de la interfaz (autorizar, rechazar, reenviar)
   y la URL configurada solo en la generación automática;
   `Notificaciones:UrlBase` corregido de `http://0.0.0.0:5299` a
   `https://localhost:7281`.

**Decisiones**
- La constancia de baja **no envía correo**: es solo registro con los
  destinatarios configurados visibles (decisión del usuario).
- Al dar de baja **no se cierran** las alertas de autorización pendientes.
- La búsqueda de notificaciones sigue siendo por código y descripción (sin
  código de inventario).
- Fecha de inicio de depreciación: relleno automático pero **editable**; el
  servidor no obliga a que coincida con la de adquisición.
- Configuración de notificaciones: **solo** los3 campos; sin valores de
  appsettings ni aviso en Configuración general.
- El enlace de los correos usa el host de la petición (no depende del
  puerto configurado) con la URL base como respaldo del job automático.

**Verificación**
- `dotnet build` →0 advertencias /0 errores
- `dotnet test` →260 pruebas en verde (142 unitarias +118 de integración)
- `dotnet format --verify-no-changes` → sin cambios

**Notas / pendientes**
- Commit **`e5dae24`** creado el2026-12-11 con todos los cambios de la sesión
  (64 archivos); esta actualización del registro queda pendiente para el
  próximo commit.
- La entrada anterior `[2026-12-03] Pruebas y documentación…` permanece
  marcada «En curso» con su verificación pendiente.

---

### [2026-12-03] Sesión — Pruebas y documentación del sistema de notificaciones
**Tipo:** Pruebas / Documentación
**Estado:** En curso
**Commit:** sin commit (cambios en working tree)

**Objetivo**
- Completar la cobertura de pruebas de la funcionalidad de notificaciones de fin de
  vida útil y de las piezas nuevas (cálculo de vida útil, autorización en cascada,
  validación de configuración, contraseña SMTP) y sincronizar `AGENTS.md` con el
  estado real del sistema.

**Subtareas**
1. Tests unitarios nuevos: `VidaUtilCalculadoraTests.cs` (7 pruebas: fecha de fin,
   años bisiestos, ventana de 30 días), `NotificacionServiceTests.cs` (12 pruebas:
   generación de alertas, no duplicados, destinatarios, enlaces, reenvío, filtros),
   `EstadosAutorizacionTests.cs` (6 pruebas: etapas de jefe/encargado, estados
   resueltos, estado desconocido).
2. Tests de integración nuevos: `NotificacionesIntegrationTests.cs` (11 pruebas:
   pantalla, permisos, generación + correo, reenvío, campana, flujo en cascada,
   rechazo con motivo) y `RolesIntegrationTests.cs` (2 pruebas: permisos del seed
   por rol).
3. `ConfiguracionValidatorTests.cs`: años de vida útil fuera de rango (0 y 101) y
   listas de correos (válida, invacía, vacía).
4. `EmailSenderTests.cs`: la contraseña SMTP se lee de la tabla `CredencialSmtp`
   (SQLite en memoria) y con respaldo en `appsettings` si no hay fila.
5. `AssetManagerWebApplicationFactory.cs`: nueva clave
   `Notificaciones:GeneracionAutomatica = false` para que el hosted service no
   interfiera en las pruebas.
6. Ajustes menores de expectativas en los tests existentes afectados por los cambios
   de permisos/seed (`Usuarios`, `Auditoria`, `Depreciacion`, `Login`, etc.).
7. `AGENTS.md`: nueva sección *Notificaciones de fin de vida útil*, documentación de
   `CredencialesSmtp`, renombre `Email:UsarSsl` → `Email:UsarTls`, seed
   `admin@hospitalbendana.com` y cobertura de pruebas actualizada.

**Decisiones**
- Desactivar la generación automática de notificaciones solo en el entorno de pruebas
  (no tocar el valor por defecto del producto: `true`).

**Verificación**
- Pendiente de ejecutar `dotnet build` y `dotnet test` al cierre de la sesión.

**Notas / pendientes**
- Ejecutar build + tests + format y commitear junto con la documentación.

---

### [2026-12-03] Commit `da2620c` — Notificaciones de baja con autorización en cascada y envío por SMTP
**Tipo:** Funcionalidad
**Estado:** Completado
**Commit:** `da2620c`

**Objetivo**
- Sistema completo de alertas de fin de vida útil de los activos: cálculo de fecha
  de fin, generación periódica de alertas, correo a los responsables y autorización
  de baja en dos etapas con constancia de quién aprobó.

**Subtareas**
1. Dominio: `VidaUtilCalculadora` (fecha de fin = `FechaFactura + AniosVidaUtil`),
   `Notificacion` (snapshot sin clave foránea), `CredencialSmtp`, permisos
   `Notificaciones.Ver/Editar/Autorizar` y validadores (`ConfiguracionValidator`
   con años de vida útil y `ListaCorreos`).
2. Infraestructura: 3 migraciones (`NotificacionesAlertasBaja`,
   `NotificacionesAutorizacionBaja`, `CredencialSmtp`), `NotificacionService`
   (691 líneas: generar, reenviar, aprobar/rechazar, filtrar), `NotificacionHostedService`
   (revisión a los ~20 s de iniciar y cada 24 h) y `EmailSender` con contraseña
   desde la tabla `CredencialesSmtp` y cifrado TLS (`UsarTls`).
3. Web: `NotificacionesController` (listado paginado con filtros, detalle con el
   mensaje enviado, panel de autorización Aprobar/Rechazar, reenviar correo), vistas
   `Index`/`Detalle`, campana en la barra superior con las 5 alertas más urgentes y
   enlaces a `Notificaciones:UrlBase/Notificaciones/Detalle/{id}`.
4. Seed: permiso `Notificaciones.Autorizar` en los roles **Jefe de departamento** y
   **Encargado AF**, listas de correos en `ConfiguracionGeneral`
   (`EmailsNotificacionBajas`, `EmailsEncargadoAf`).

**Decisiones**
- **Contraseña SMTP en la tabla `CredencialSmtp`** (Id=1) y no en `appsettings.json`:
  queda fuera de Git y la tabla no implementa `IAuditable` para que la contraseña no
  aparezca en la bitácora. `Email:Password` solo actúa como respaldo.
- **`Notificacion` es un snapshot sin FK y no implementa `IAuditable`** (igual que
  `Depreciacion`) para no llenar la bitácora; las decisiones de autorización sí se
  registran manualmente con `IAuditoriaService`.
- **Autorización en cascada** `Pendiente` → `PendienteEncargado` → `Autorizada`/
  `Rechazada` con validación de etapa en `EstadosAutorizacion.ValidarEtapa`; la baja
  final del activo no queda bloqueada y la realiza el encargado AF desde el catálogo.
- **Una sola alerta por activo** cuando faltan 30 días o menos (o ya pasó la fecha),
  excluyendo activos sin `FechaFactura` y los que están en estado `Baja`.
- **Primero persistir la constancia y después enviar el correo** (el envío puede
  fallar sin perder el registro).

**Verificación**
- `dotnet build` y `dotnet test` en verde en el momento del commit (pruebas de este
  commit: unitarias de calculadora, servicio, etapas y configuración; integración de
  notificaciones, pantalla y permisos).

**Notas / pendientes**
- Completar la documentación en `AGENTS.md` y ampliar la cobertura (entrada de
  2026-12-03 anterior en este registro).

---

### [2026-12-01] Commit `fee8a4a` — Commit inicial: control de activos fijos
**Tipo:** Funcionalidad
**Estado:** Completado
**Commit:** `fee8a4a`

**Objetivo**
- Punto de partida del repositorio: **Fase 1** completa (login, usuarios,
  roles/permisos, configuración general y auditoría) más los módulos de **activos**,
  **catálogos** y **depreciación**.

**Subtareas**
1. Solución .NET 10 en capas (`Domain`, `Application`, `Infrastructure`, `Web`) con
   `AssetManager.slnx` y compilar tratando advertencias como errores.
2. Fase 1: Identity con `ApplicationUser`/`Rol`/`RolPermiso`, atributo
   `[RequierePermiso]` con caché por usuario, CRUD de usuarios y roles con matriz de
   permisos, configuración general (logo subido a `wwwroot/uploads/logos`) y auditoría
   con `AuditoriaInterceptor` + pantalla `/Auditoria`.
3. Seguridad: bloqueo por intentos, política de contraseñas, cookies duras,
   antiforgery, desactivación por inactividad y reactivación por código enviado por
   correo (con proveedor `Archivo` para entorno sin SMTP).
4. Módulos de activos, catálogos y depreciación (con sus pruebas unitarias y de
   integración sobre SQLite).

**Decisiones**
- **SQLite solo en pruebas** (unitarias en memoria e integración con archivo
  temporal); el producto usa exclusivamente SQL Server y las migraciones se generan
  para él.
- **Compañero `DbSeeder` con `EnsureCreatedAsync`** en pruebas: crea el esquema desde
  el modelo vigente sin depender de migraciones.
- **Empresa inicial del seed:** `Hospital Bendaña`.

**Verificación**
- `dotnet build` / `dotnet test` en verde en el momento del commit.

**Notas / pendientes**
- Fase 2 (asignaciones, mantenimientos, reportes, importación Excel) **no iniciada**:
  requiere instrucción explícita del usuario.
