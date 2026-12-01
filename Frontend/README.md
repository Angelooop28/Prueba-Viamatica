# Frontend — Viamatica ISP (Angular 18)

Aplicación web SPA desarrollada en **Angular 18** con arquitectura modular (`NgModules`), carga diferida por rutas (`loadChildren`) y estilos responsivos con **Tailwind CSS**.

## Estructura Interna (`src/app/`)

- **`core/`:** Servicios singleton (`AuthService`, `IspApiService`, `MenuService`, `ThemeService`, `LoadingService`, `NotificationService`), guards funcionales (`authGuard`, `guestGuard`, `roleGuard`), `ApiHttpInterceptor` y modelos TypeScript estrictos.
- **`shared/`:** `MainLayoutComponent` (barra lateral dinámica por rol, drawer móvil y selector de tema claro/oscuro), `ModalComponent`, `PaginationComponent`, `SpinnerComponent`, `ToastContainerComponent` y pipes de presentación de estados.
- **`features/`:**
  - `auth` (`/auth/login`): Inicio de sesión reactivo y recuperación de contraseña.
  - `welcome` (`/welcome`): Resumen operativo diario según rol y listado de altas pendientes para gestores.
  - `dashboard` (`/dashboard`): Indicadores y gráficas con `Chart.js` filtrables por rango de fechas (`ADMIN`).
  - `admin-users` (`/admin/users`): Mantenimiento de usuarios, aprobaciones y carga masiva Excel/CSV (`ADMIN`).
  - `gestor-turns` (`/gestor/turns`): Asignación de cajeros a cajas (máx. 2), generación de turnos y solicitud de altas (`GESTOR`).
  - `cashier` (`/cashier/operations`, `/cashier/clients`): Apertura/cierre concurrente de caja, cola de atención, contratación, pagos, cambios de plan/forma de pago, cancelaciones y cartera de clientes (`CAJERO`).

## Requisitos Previos

- Node.js `20+` y `npm`

## Desarrollo Local

Con el Backend activo en `http://localhost:5000`, ejecuta desde `Frontend/`:

```bash
npm install
npm start
```

El servidor de desarrollo queda disponible en `http://localhost:4200` y redirige las peticiones `/api` mediante `proxy.conf.json`.

## Build de Producción

```bash
npm run build
```

Los artefactos optimizados se generan en `dist/isp-frontend/browser` y pueden servirse con Nginx (`Dockerfile` / `nginx.conf`) o localmente con `node server.js`.
