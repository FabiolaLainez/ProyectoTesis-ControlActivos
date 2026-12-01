# AGENTS.md — AssetManager

Aplicación MVC on-premise para el control de activos fijos. Este repositorio contiene
únicamente la **Fase 1**: login, usuarios, roles/permisos, configuración general y
auditoría. No implementar entidades ni pantallas de activos, categorías, fotos,
asignaciones, mantenimientos, notificaciones, reportes o importación Excel.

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
| `Email:Proveedor` | Proveedor de envío: `Smtp` o `Archivo` (guarda en `Email:CarpetaLocal`) |
| `Email:Host` | Servidor SMTP; obligatorio si `Email:Proveedor` es `Smtp` |
| `Email:Port` / `Email:Usuario` / `Email:Password` | Credenciales SMTP |
| `Email:Remitente` / `Email:NombreRemitente` | Remitente de los correos del sistema |
| `Email:UsarSsl` | Cifrado SSL del servidor SMTP (`true`) |
| `Email:CarpetaLocal` | Carpeta de respaldo cuando no hay SMTP (`App_Data/correos`) |
| `Seed:AdminEmail` | Administrador inicial (`admin@empresa.local`) |
| `Seed:AdminPassword` | Contraseña temporal (`Admin123!`; cambiar en producción) |

El administrador inicial debe cambiar la contraseña en el primer acceso. Los usuarios
y claves reales no deben versionarse en `appsettings.Production.json`.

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
  auditoría de configuración, invalidación de caché, desactivación por inactividad y
  reactivación mediante código enviado por correo (con un `IEmailSender` de prueba).
- Las pruebas unitarias cubren política de contraseñas, bloqueo, caché de permisos,
  interceptor de auditoría, validación de `ImagenesPath` y del código de reactivación.

## Notas para agentes

- Después de cada cambio ejecutar `dotnet build AssetManager.slnx` y
  `dotnet test AssetManager.slnx`.
- No eliminar ni sobrescribir migraciones existentes; crear una nueva.
- SQLite se usa únicamente en las pruebas: el producto debe quedar siempre en SQL Server,
  sin `UseSqlite`, claves de configuración ni paquetes SQLite en `src/`.
- No iniciar la Fase 2 sin una instrucción explícita.
