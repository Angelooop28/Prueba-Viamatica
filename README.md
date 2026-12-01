# Viamatica ISP — Sistema de Gestión Comercial, Cajas y Turnos

Plataforma web full-stack para la administración operativa y comercial de un proveedor de servicios de internet (ISP): control de cajas con exclusividad concurrente, emisión atómica de turnos de atención, gestión de cartera de clientes y ciclo de vida de contratos y pagos.

## Stack Tecnológico

- **Backend:** .NET 8 (ASP.NET Core Web API, Onion Architecture, EF Core 8, Dapper, FluentValidation, Serilog)
- **Seguridad:** Tokens JWE con payload cifrado (`AES-256-CBC-HMAC-SHA512`), contraseñas con `BCrypt` y datos sensibles en reposo cifrados con `AES-256` + índice ciego `SHA-256`
- **Base de Datos:** PostgreSQL 16 (esquema `snake_case`, procedimientos en `PL/pgSQL` e índices de búsqueda)
- **Frontend:** Angular 18 (`NgModules` + Lazy Loading, TypeScript estricto, Tailwind CSS, Chart.js, modo claro/oscuro)
- **Despliegue:** Docker Compose (`postgres:16-alpine` + `.NET 8 Alpine` + `Nginx 1.27 Alpine`) y lanzador local Windows (`start-local.ps1`)

## Organización del Proyecto

```text
.
├── Backend/
│   ├── src/
│   │   ├── Isp.Domain/            # Entidades de negocio, constantes, modelos de lectura, excepciones e interfaces
│   │   ├── Isp.Application/       # Casos de uso, DTOs y validaciones con FluentValidation
│   │   ├── Isp.Infrastructure/    # EF Core, Dapper, seguridad JWE/AES-256, Serilog y lectura/escritura Excel/CSV
│   │   └── Isp.API/               # Controladores REST, middleware RFC 7807 (ProblemDetails) y configuración HTTP
│   ├── Dockerfile
│   └── README.md
├── Frontend/
│   ├── src/app/
│   │   ├── core/                  # Guards, interceptor HTTP, servicios globales y contratos tipados
│   │   ├── shared/                # Layout principal, navegación dinámica, modales, paginación, toasts y pipes
│   │   └── features/              # Módulos por rol cargados bajo demanda (auth, welcome, dashboard, users, turns, cashier)
│   ├── Dockerfile
│   ├── nginx.conf
│   ├── server.js                  # Servidor estático + proxy inverso para ejecución local en producción
│   └── README.md
├── Database/
│   ├── 01_schema_and_indexes.sql  # DDL idempotente de tablas, claves foráneas e índices
│   └── 02_stored_procedures.sql   # Funciones PL/pgSQL para turnos atómicos y reportería
├── Postman/
│   └── Viamatica_ISP_API.postman_collection.json
├── docker-compose.yml
└── start-local.ps1                # Script de arranque/parada local sin Docker
```

## Ejecución Rápida

### Opción A — Con Docker Compose

```bash
docker compose up -d --build
```

### Opción B — Ejecución Local en Windows (sin Docker)

```powershell
.\start-local.ps1
```

Para detener los servicios locales:

```powershell
.\start-local.ps1 -StopOnly
```

## Accesos y Credenciales Iniciales

- **Aplicación Web:** `http://localhost:4200`
- **Documentación Swagger:** `http://localhost:5000/swagger`
- **Healthcheck:** `http://localhost:5000/health`

Al iniciar por primera vez, el sistema ejecuta las migraciones, registra las funciones `PL/pgSQL` y carga los catálogos, planes de internet, cajas, menús por rol y usuarios iniciales:

| Rol | Usuario | Contraseña | Permisos principales |
| :--- | :--- | :--- | :--- |
| `ADMIN` | `admin2026` | `Admin2026` | Dashboard analítico, gestión/aprobación de usuarios y carga masiva |
| `GESTOR` | `gestor2026` | `Gestor2026` | Asignación de cajeros a cajas (máx. 2), emisión de turnos y solicitud de altas |
| `CAJERO` | `cajero001` | `Cajero2026` | Apertura exclusiva de caja, atención de turnos, contratos, pagos y clientes |
| `CAJERO` | `cajero002` | `Cajero2026` | Apertura exclusiva de caja, atención de turnos, contratos, pagos y clientes |

Para detalles específicos de cada capa, revisa [`Backend/README.md`](./Backend/README.md) y [`Frontend/README.md`](./Frontend/README.md).
