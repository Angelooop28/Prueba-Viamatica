# Backend — Viamatica ISP (.NET 8 Web API)

Servicio RESTful construido sobre **.NET 8** bajo **Onion Architecture** para gestionar seguridad, usuarios, cajas, turnos, clientes, contratos y pagos.

## Capas de la Solución (`Isp.sln`)

- **`Isp.Domain`:** Entidades del modelo, constantes de reglas de negocio (`RoleNames`, `UserStatusCodes`, `ContractStatusCodes`, `BusinessLimits`), excepciones de dominio y contratos de repositorio.
- **`Isp.Application`:** Servicios de aplicación por módulo, DTOs de entrada/salida y validaciones con `FluentValidation`.
- **`Isp.Infrastructure`:**
  - `AppDbContext` (`Npgsql.EntityFrameworkCore.PostgreSQL` + `UseSnakeCaseNamingConvention`) con filtros globales de borrado lógico (`ISoftDeletable`).
  - Repositorios `Dapper` para invocar las funciones `PL/pgSQL` (`fn_generate_next_turn`, `fn_get_welcome_summary` y `fn_get_admin_dashboard_metrics`).
  - `JweTokenService` (emisión de tokens JWE firmados y cifrados) + validación activa de sesión en `JwtBearerEvents`.
  - `AesFieldEncryptor` (cifrado `AES-256-CBC` con IV aleatorio + hash `SHA-256` normalizado para búsquedas e índices únicos sobre correo e identificación).
  - `SpreadsheetService` (`ClosedXML` + `CsvHelper`) para plantillas e importación masiva `.xlsx` / `.csv`.
  - `Serilog` con salida segregada en `logs/audit-.log` (operaciones CRUD) y `logs/system-.log` (autenticación, advertencias y errores).
- **`Isp.API`:** Controladores HTTP delgados, `GlobalExceptionHandlerMiddleware` con formato estándar **RFC 7807 (`ProblemDetails`)**, compresión `Brotli`/`Gzip` y documentación OpenAPI/Swagger.

## Requisitos Previos

- .NET SDK `8.0.x`
- PostgreSQL `16+`

## Ejecución en Desarrollo

1. Ajusta la cadena `ConnectionStrings:DefaultConnection` en `src/Isp.API/appsettings.Development.json` apuntando a tu instancia PostgreSQL.
2. Compila y levanta el proyecto desde la carpeta `Backend/`:

```bash
dotnet restore Isp.sln
dotnet run --project src/Isp.API/Isp.API.csproj
```

Al arrancar, `DatabaseInitializer` aplica automáticamente las migraciones pendientes, instala `Database/02_stored_procedures.sql` y pobla los datos semilla si la base está vacía.

- **URL base:** `http://localhost:5000`
- **Swagger UI:** `http://localhost:5000/swagger`
- **Healthcheck:** `http://localhost:5000/health`

## Compilación de Producción

```bash
dotnet build Isp.sln -c Release
```
