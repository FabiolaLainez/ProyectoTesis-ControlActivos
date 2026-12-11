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

### [2026-12-04] Sesión — Correcciones: cuenta de departamento, constancias de baja, depreciación, configuración de notificaciones y detalle con imágenes
**Tipo:** Funcionalidad / Bug / Mejora
**Estado:** Completado
**Commit:** sin commit (cambios en working tree desde `0905039`)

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
- Todo sigue **sin commitear** desde `0905039`; sugerido crear el commit de
  esta sesión.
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
