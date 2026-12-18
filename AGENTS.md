# AGENTS.md — AssetManager

Aplicación MVC on-premise para el control de activos fijos. El repositorio incluye la
**Fase 1** completa (login, usuarios, roles/permisos, configuración general y auditoría)
y los módulos de activos, catálogos y depreciación, más el **sistema de notificaciones
de fin de vida útil**. No implementar sin instrucción explícita: asignaciones,
mantenimientos, reportes ni importación Excel.

## Estructura

```
src/
  AssetManager.Domain/          Entidades, catálogo de permisos y contratos de auditoría
  AssetManager.Application/     DTOs, validadores, interfaces y resultados paginados
  AssetManager.Infrastructure/  EF Core, Identity, interceptores, servicios y migraciones
  AssetManager.Web/             ASP.NET Core MVC, controladores, vistas y seguridad
tests/
  AssetManager.UnitTests/          Pruebas de validadores, caché, auditoría y bloqueo
  AssetManager.IntegrationTests/   Pruebas HTTP con WebApplicationFactory + SQLite (solo pruebas)
```

La solución usa `AssetManager.slnx` (formato de solución de .NET 10).

## Requisitos

- **.NET 10 SDK**.
- **SQL Server** para el entorno real: es el único proveedor del producto y las
  migraciones se generan para él.
- **SQLite** exclusivamente en los proyectos de pruebas (unitarias en memoria y
  integración con archivo temporal por prueba); el código de `src/` no depende de él.
- Opcional: `dotnet-ef` 10.0.14 para crear/aplicar migraciones.

En esta máquina el SDK se instaló en `%LOCALAPPDATA%\Microsoft\dotnet` y no está en el
`PATH` global. Antes de ejecutar comandos de .NET:

```powershell
$env:Path = "$env:LOCALAPPDATA\Microsoft\dotnet;$env:Path"
```

## Comandos

```powershell
# Restaurar, compilar y probar
dotnet restore AssetManager.slnx
dotnet build AssetManager.slnx
dotnet test AssetManager.slnx

# Verificar formato y estilo (lint)
dotnet format AssetManager.slnx --verify-no-changes --no-restore

# Aplicar el formato automáticamente
dotnet format AssetManager.slnx --no-restore

# Ejecutar la aplicación con SQL Server (appsettings.json)
dotnet run --project src/AssetManager.Web
```

La compilación trata las advertencias como errores (`TreatWarningsAsErrors=true`).
Debe quedar siempre con **0 advertencias y 0 errores**.

### Migraciones EF Core

El proyecto de infraestructura incluye `ApplicationDbContextFactory`, que lee
`appsettings.json` desde el directorio actual. Ejecutar los comandos desde
`src/AssetManager.Web` para que tome la cadena de conexión del proyecto web:

```powershell
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\Microsoft\dotnet"
$env:Path = "$env:USERPROFILE\.dotnet\tools;$env:Path"

Set-Location src/AssetManager.Web
dotnet ef migrations add NombreMigracion --project ../AssetManager.Infrastructure --startup-project .
dotnet ef database update --project ../AssetManager.Infrastructure --startup-project .
```

La aplicación aplica las migraciones automáticamente al iniciar con SQL Server. En las
pruebas (SQLite) `DbSeeder` usa `EnsureCreatedAsync`, que crea el esquema desde cero con
el modelo vigente.

## Configuración

Claves principales en `src/AssetManager.Web/appsettings.json`:

| Clave | Uso |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server (único proveedor del producto) |
| `Seguridad:MaxIntentosFallidos` | Intentos antes del bloqueo (5) |
| `Seguridad:MinutosBloqueo` | Duración del bloqueo (15) |
| `Seguridad:DiasInactividad` | Días sin acceso antes de desactivar una cuenta (90) |
| `Seguridad:DesactivacionAutomatica` | Activa la revisión diaria de cuentas inactivas (`true`) |
| `Seguridad:MinutosVigenciaCodigoReactivacion` | Vigencia del código de reactivación (15) |
| `Seguridad:MaxIntentosCodigoReactivacion` | Intentos permitidos del código de reactivación (5) |
| `Seguridad:DominiosCorreoPermitidos` | Lista blanca de dominios de correo, separados por `;` o `,` (`hospitalbendana.com;gmail.com;outlook.com`) |
| `Email:Proveedor` | Proveedor de envío: `Smtp` o `Archivo` (guarda en `Email:CarpetaLocal`) |
| `Email:Host` | Servidor SMTP; obligatorio si `Email:Proveedor` es `Smtp` |
| `Email:Port` / `Email:Usuario` | Credenciales SMTP |
| `Email:Password` | Respaldo de la contraseña SMTP; **la contraseña real vive en la tabla `CredencialesSmtp`** (Id=1, fuera de Git y de la auditoría) |
| `Email:Remitente` / `Email:NombreRemitente` | Remitente de los correos del sistema |
| `Email:UsarTls` | Cifrado TLS (STARTTLS) del servidor SMTP (`true`; obligatorio en el587) |
| `Email:CarpetaLocal` | Carpeta de respaldo cuando no hay SMTP (`App_Data/correos`) |
| `Notificaciones:GeneracionAutomatica` | Activa la generación diaria de alertas de baja (`true`) |
| `Notificaciones:UrlBase` | URL de respaldo para los enlaces de los correos (la generación automática); desde la interfaz se usa el host de la petición |
| `Seed:AdminEmail` | Administrador inicial (`admin@hospitalbendana.com`) |
| `Seed:AdminPassword` | Contraseña temporal (`Admin123!`; cambiar en producción) |

El administrador inicial debe cambiar la contraseña en el primer acceso. Los usuarios
y claves reales no deben versionarse en `appsettings.Production.json`.

**Claves obligatorias de correo**: `Email:Remitente` y `Seed:AdminEmail` **no tienen
valor por defecto en el código**; si faltan o están vacías, la aplicación no arranca
(validación en `Program.cs` con mensaje claro, y `DbSeeder` también falla si no
encuentra `Seed:AdminEmail`). Así nunca se envía desde un correo inventado ni se crea
un administrador con un correo hardcodeado. Los placeholders de las vistas de cuentas
usan `usuario@correo.com` (solo texto de ayuda).

**Contraseña SMTP**: la contraseña del usuario de correo se guarda en la tabla
**`CredencialesSmtp`** (registro único `Id = 1`), nunca en `appsettings.json` ni en
Git. La tabla **no** implementa `IAuditable` para que la contraseña no aparezca en la
bitácora de auditoría. `Email:Password` queda vacío y solo actúa como respaldo. Para
cambiarla:

```sql
UPDATE CredencialesSmtp SET Password = 'nueva-contraseña', FechaModificacion = SYSUTCDATETIME() WHERE Id = 1;
```

En **Configuración general** el logo se sube como archivo (PNG/JPG/GIF/WEBP, máximo 2 MB)
y se guarda en `wwwroot/uploads/logos`. `ImagenesPath` sigue existiendo en la entidad como
ruta absoluta del servidor para las fotos de activos (Fase 2), pero no se edita ni se usa
en esa pantalla: se conserva su valor mediante un campo oculto. Las imágenes de activos se
gestionarán desde el catálogo de activos. La empresa inicial del seed es `Hospital Bendaña`.

## Inactividad y reactivación de cuentas

- Un `BackgroundService` revisa las cuentas al iniciar y cada 24 horas. Desactiva las
  cuentas activas cuyo `UltimoAcceso` (o `FechaCreacion` si nunca accedieron) supera
  `Seguridad:DiasInactividad`. **Nunca desactiva usuarios con el rol Administrador**.
- La desactivación automática marca `DesactivadoPorInactividad`, actualiza
  `SecurityStamp` (invalida la cookie) y registra la auditoría con el motivo.
- La reactivación se hace desde **Iniciar sesión → «¿Cuenta desactivada por inactividad?»**:
  se solicita un código de 6 dígitos al correo, se guarda su hash con
  `IPasswordHasher<ApplicationUser>` y se valida con vigencia e intentos limitados.
- Solo las cuentas desactivadas por inactividad pueden reactivarse por correo. Si un
  administrador desactiva una cuenta manualmente, debe activarla desde **Usuarios**.
- El código nunca se escribe en logs ni en auditoría. Si `Email:Proveedor` es `Archivo`,
  el correo completo se guarda en `Email:CarpetaLocal` (fuera de `wwwroot`) para pruebas.

## Notificaciones de fin de vida útil

- **Fecha de fin** = `FechaFactura + AniosVidaUtil` (años configurables en
  **Notificaciones → Configuración**, por defecto 5); se ignora el registro de
  depreciación.
- `NotificacionHostedService` revisa a los ~20 segundos de iniciar y luego cada 24 horas
  (deshabilitable con `Notificaciones:GeneracionAutomatica`). Genera **una sola alerta
  por activo** cuando faltan 30 días o menos para la fecha de fin (o si ya pasó),
  excluyendo activos sin `FechaFactura` y los que ya están en estado `Baja`.
- El correo sale a `ConfiguracionGeneral.EmailsNotificacionBajas` (jefes de área,
  etapa 1) y `EmailsEncargadoAf` (etapa 2), listas separadas por `;` o `,`;
  ambos, junto con `AniosVidaUtil`, se editan en **Notificaciones → Configuración**
  (`NotificacionConfiguracionDto`), no en Configuración general. Primero se
  persiste la constancia y después se intenta el envío.
- **Autorización de baja en cascada** (`EstadosAutorizacion`):
  `Pendiente` (jefe de área) → `PendienteEncargado` (encargado AF) → `Autorizada`
  o `Rechazada` (con motivo). Cada etapa envía su correo con enlace a
  `Notificaciones:UrlBase/Notificaciones/Detalle/{id}`; quien aprueba queda registrado
  con nombre, correo y fecha. El permiso `Notificaciones.Autorizar` se asigna en el
  seed a los roles **Jefe de departamento** y **Encargado AF**; la validación de etapa
  es `EstadosAutorizacion.ValidarEtapa` (unit-testeada). La baja final del activo no
  queda bloqueada: la realiza el encargado AF desde el catálogo.
- **Pantalla Notificaciones** (`NotificacionesController`): listado paginado con
  filtros (correo y autorización) estilo auditoría, detalle con el mensaje enviado,
  panel de autorización (Aprobar/Rechazar) y botón **Reenviar correo**.
  Permisos: `Notificaciones.Ver` para consultar, `Notificaciones.Editar` para
  reenviar y `Notificaciones.Autorizar` para aprobar/rechazar.
- **Configuración de notificaciones** (`/Notificaciones/Configuracion`): pantalla
  con los ajustes del módulo (años de vida útil, correos de jefes y del encargado
  AF) sobre la fila única de `ConfiguracionGeneral`, sin tocar empresa, logo ni
  ruta de imágenes. Se ve con `Notificaciones.Ver` y se guarda con
  `Notificaciones.Editar`; la auditoría se genera por `IAuditable`.
- **Campana en la barra superior**: contador de alertas activas (el activo aún no se
  dio de baja) con desplegable de las 5 más urgentes.
- La entidad `Notificacion` es un snapshot sin clave foránea (igual que `Depreciacion`)
  y **no** implementa `IAuditable` para no llenar la bitácora de auditoría; las
  decisiones de autorización sí se registran manualmente con `IAuditoriaService`.

## Convenciones de código

- UI, mensajes, validaciones y nombres de cara al usuario **en español**.
- `async`/`await` en todo el flujo; nunca `.Result` ni `.Wait()`.
- `AsNoTracking()` en todas las lecturas.
- Paginación obligatoria en listados (`PagedResult<T>`; tamaños permitidos 10/20/50).
- Evitar N+1: proyectar con `Select`, usar `Include` solo cuando sea necesario y
  agrupar consultas relacionadas.
- Validación con **DataAnnotations + FluentValidation**. Los controladores usan
  `ValidarAsync` y traducen `ResultadoOperacion` a `ModelState`.
- Bootstrap 5, layout responsive y sidebar dinámico según permisos.
- Namespaces con formato file-scoped; directivas `using` del sistema primero.
- Las vistas Razor usan 2 espacios de indentación (ver `.editorconfig`).

## Seguridad y autorización

- ASP.NET Core Identity con `ApplicationUser`, `Rol` y la tabla puente `RolPermiso`.
- Todo controlador/acción protegido lleva `[RequierePermiso("Modulo.Accion")]`.
- Los permisos se cachean por usuario; cualquier cambio de roles/permisos invalida
  la caché mediante `PermisoCacheVersion`.
- Todos los POST validan antiforgery (`AutoValidateAntiforgeryTokenAttribute`).
- Cookies `HttpOnly`, `SameSite=Lax` y `Secure` en producción.
- Bloqueo de cuenta configurable; los intentos fallidos y el login/logout se auditan
  manualmente desde `AccountController`.
- Los formularios de cuentas (login, crear/editar usuario, primer acceso,
  recuperación y reactivación) solo aceptan correos de los dominios de
  `Seguridad:DominiosCorreoPermitidos`; la regla vive en `ReglasCorreo.DominioPermitido`
  y las opciones en `OpcionesDominiosCorreo` (una clave vacía vuelve al valor por defecto).
- Nunca registrar contraseñas, tokens ni hashes en logs o auditoría.
- El rol **Administrador** no puede renombrarse, debe conservar todos los permisos y
  un usuario no puede desactivarse ni quitarse a sí mismo ese rol.

## Auditoría

`AuditoriaInterceptor` (EF Core `SaveChangesInterceptor`) genera registros para las
entidades que implementan `IAuditable`: `ApplicationUser`, `Rol`, `RolPermiso` y
`ConfiguracionGeneral`. Los cambios de `RolPermiso` se agrupan por rol. Los eventos
`Login`, `LoginFallido` y `Logout` se registran manualmente. Los índices principales
son `(Entidad, EntidadId)` y `Fecha`.

## Pruebas

```powershell
dotnet test AssetManager.slnx
dotnet test tests/AssetManager.UnitTests/AssetManager.UnitTests.csproj
dotnet test tests/AssetManager.IntegrationTests/AssetManager.IntegrationTests.csproj
```

- Las pruebas de integración levantan la app real con `WebApplicationFactory<Program>`,
  entorno `Development` y `AllowAutoRedirect=false`. Cada prueba usa su propia base
  SQLite temporal: la fábrica inyecta el proveedor directamente en el `DbContext`
  (`ConfigureTestServices`), ya que el producto no tiene ninguna clave ni rama para
  SQLite.
- Para formularios usan tokens antiforgery extraídos del HTML.
- Cubren login correcto/fallido/bloqueado, acceso autorizado/denegado, CRUD auditado,
  auditoría de configuración, invalidación de caché, desactivación por inactividad,
  reactivación mediante código enviado por correo (con un `IEmailSender` de prueba)
  y el flujo de notificaciones de baja (generación, pantalla, reenvío, permisos,
  autorización en cascada y rechazo con motivo).
- Las pruebas unitarias cubren política de contraseñas, bloqueo, caché de permisos,
  interceptor de auditoría, validación de `ImagenesPath` y del código de reactivación,
  la calculadora de vida útil, el servicio de notificaciones, las etapas de
  autorización, el validador de configuración (años de vida útil y listas de correos)
  y la lista blanca de dominios de correo.

## Notas para agentes

- Después de cada cambio ejecutar `dotnet build AssetManager.slnx` y
  `dotnet test AssetManager.slnx`.
- No eliminar ni sobrescribir migraciones existentes; crear una nueva.
- SQLite se usa únicamente en las pruebas: el producto debe quedar siempre en SQL Server,
  sin `UseSqlite`, claves de configuración ni paquetes SQLite en `src/`.
- No iniciar la Fase 2 sin una instrucción explícita.
