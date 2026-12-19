# Estandarización fase 2 en la veterinaria — resultado

ADR 0003 §5 (zona horaria), §6 (permisos), §7 (auditoría), §10 (CI y `/health/ready`) y el proxy de autenticación.
Rama `feat/dotnet-backend`, sin push. Fecha: 2026-12-19.

## Qué quedó hecho

### Permisos (§6)
- Catálogo único `modulo.accion` (38 permisos) en `Shared/Infrastructure/Security/Permissions.cs`.
- Roles editables por la clínica: tabla `roles` con `code`, `name`, `description`, `is_system`, `permissions text[]`. Los 10 roles del
  antiguo enum `RoleName` son roles semilla (`SystemRoles`) con permisos que reproducen exactamente lo que cada uno podía hacer
  (comparado ruta por ruta con un volcado de las reglas viejas `AccessRules` + `RequireRoles`, que se eliminaron).
- Mapa central `EndpointAccessMap` (341 rutas: 250 con permiso, 30 autenticadas, 34 de plataforma, 27 públicas) aplicado por un filtro
  común (`EndpointAccessGuard.Enforce` dentro de `TenantMiddleware`). La API no arranca si una ruta no está clasificada, si el mapa
  nombra una ruta inexistente, un permiso inexistente o una ruta de plataforma sin política. `FeatureGateMap` se verifica igual al arrancar.
- Permisos efectivos en el JWT (claim `permissions`) y en `GET /api/auth/me`; la impersonación lleva los del usuario suplantado.
- API nueva: `GET/POST /api/roles`, `PUT/DELETE /api/roles/{id}`, `GET /api/roles/permissions`, `PUT /api/user/{id}/roles`.
- Frontend: menú, inicio, Configuración, preferencias, catálogos y selector de sucursales por permiso (`config/permissions.ts`);
  pantalla **Configuración → Roles y permisos**; roles del usuario cargados de la API y editables desde su detalle.

### Hora por sucursal (§5)
- `branches.time_zone` (IANA, `America/Lima` por defecto), `PUT /api/branches/{id}` y pantalla **Configuración → Sucursales**.
- `IBranchClock` inyectable (con `TimeProvider`) en todos los servicios de clínica: ventas, caja, tesorería, inventario (incluido el
  vencimiento de lotes), agenda, clínica, trabajo de campo, reportes (la edad promedio dejó de usar `CURRENT_DATE`), preferencias y portal
  público. `IClock` queda solo para la plataforma.

### Auditoría (§7)
- `audit_logs` por clínica, UUID v7, `timestamptz` UTC, autor, IP, sucursal, antes/después en `jsonb`, marca de soporte
  (`impersonated_by`). Trigger que rechaza `UPDATE`/`DELETE`/`TRUNCATE` (también en `platform.platform_audit_logs`).
- Catálogo único `AuditEvents` (46 eventos): dinero (ventas, cobros, caja, tesorería, egresos, transferencias, cuentas por pagar),
  accesos (login correcto/fallido, logout, sucursal elegida, cambio/recuperación de contraseña, usuarios, roles, sesión de soporte) y
  clientes/pacientes; más sucursal modificada. Se escribe con `Stage` en la misma transacción.
- `GET /api/audit-logs` y `/catalog` con permiso `audit.view`; pantalla **Configuración → Registro de actividad**.

### Salud, proxy y CI
- `/health`, `/health/ready` (y bajo `/api`): `SELECT 1` con tope de 2 s; si falla, 503 `SERVICE_UNAVAILABLE` con el cuerpo de error.
- Nginx: en `vet-app` `/api/auth/*` y `/api/platform/*` → 404; `vet-admin` va entero al panel (su BFF); `vet.gaedet.com` al sitio
  comercial con solo `/api/public/*` del backend. `docker-compose` suma los servicios `admin` y `public`.
- `.github/workflows/ci.yml`: backend build + test contra un servicio PostgreSQL 16 (`VET_TEST_DB`), y `npm ci`/lint/build por frontend.

## Decisiones (lo que el ADR no fijaba; se eligió lo más seguro)

1. **Administrador bloqueado**: `ROLE_ADMIN` tiene siempre todos los permisos y no se edita ni elimina; no se puede quitar el último
   administrador activo ni quitárselo uno mismo. Evita que una clínica se quede sin acceso.
2. **Roles de fábrica editables pero no eliminables**; los propios solo se eliminan sin usuarios asignados. Código propio `ROLE_X_<NOMBRE>`.
3. **Efecto de un cambio de permisos**: al renovar el token (≤ 15 min) o en el siguiente login; desactivar un usuario sigue siendo
   inmediato. Igual que en el hotel.
4. **`ROLE_USER` conserva su acceso de «usuario autenticado»** (agenda, ver clientes, empleados e inventario, órdenes de cirugía), que es
   lo que tenía. Revisar con negocio si debe quedarse así.
5. **Dos diferencias deliberadas** con las reglas viejas: `GET /api/employees/by-roles` se abre a `employees.view` (ya podían listar
   empleados) y escribir categorías de productos pide `inventory.manage` (antes cualquiera con sesión). Ver `docs/autorizacion.md`.
6. **El menú muestra todo lo que la API permite**: como todos los roles tienen `appointments.view`, `customers.view` e `inventory.view`,
   un cajero ve ahora Agenda, Clientes e Inventario (antes el menú los ocultaba por rol aunque la API los dejaba usar). La clínica lo
   ajusta quitando permisos al rol.
7. **«Todas las sucursales» en el selector**: antes administrador o gerente; ahora quien tenga `settings.branch` o `branches.manage`
   (en los roles semilla, los mismos dos).
8. **Fechas de negocio siguen en hora de pared de la sucursal** (`timestamp without time zone`), no en UTC: pasarlas a UTC cambia el
   significado de todos los datos existentes y va con la migración a UUID (§8). Solo `audit_logs` (nueva) es `timestamptz` UTC.
9. **Token de plataforma en rutas de clínica → 403** aunque sea válido (el soporte entra solo impersonando).
10. **`/api` de negocio sigue abierto en `vet-app`** (con token y permiso): el navegador usa el BFF, pero cerrarlo del todo podía romper
    algo no revisado (descargas, enlaces directos). Solo se cierran las rutas de autenticación y plataforma, como pide el encargo.

## Archivos principales

- Backend: `Shared/Infrastructure/Security/{Permissions,EndpointAccessMap,EndpointAccessGuard}.cs` (se borró `AccessRules.cs`),
  `Shared/Infrastructure/Time/{Clock,BranchClock}.cs`, `Shared/Infrastructure/Health.cs`, `Modules/Audit/{AuditEvents,AuditLog}.cs`,
  `Modules/Users/Application/RoleServices.cs`, migraciones `Tenant/20261219205606_PermissionsAuditTimeZone` y
  `Platform/20261219205636_PlatformAuditAppendOnly`; servicios de ventas, caja, finanzas, clientes, usuarios, auth, sucursales y
  plataforma con eventos de auditoría.
- Pruebas: `VetSaas.Tests/{PermissionsTests,AuditTests,BranchClockTests,TestSupport}.cs`.
- Frontend app: `config/permissions.ts`, `config/navigation.ts`, `config/settings.ts`, `services/{roles,audit}-service.ts`,
  `dashboard/settings/{roles,audit,branches}/page.tsx`, usuarios (formulario y detalle). Panel: etiquetas de roles.
- `nginx/nginx.conf`, `docker-compose.yml`, `.github/workflows/ci.yml`.
- Docs: `docs/autorizacion.md`, `docs/trazabilidad.md`, `docs/zona-horaria.md`, `CLAUDE.md`, `README.md`.

## Commits

- `8c4cbc4` feat(backend): permisos por rol editable, mapa central de acceso, hora por sucursal, auditoría y /health/ready
- `a000100` feat(front): menú y pantallas por permisos, roles editables, registro de actividad y zona por sucursal
- `561933f` feat(deploy): el navegador no llega a las rutas de autenticación del backend
- `1115033` ci: compilar y probar backend con PostgreSQL real y lint/build de los tres frontends
- `e5fadcb` docs: autorización por permisos, trazabilidad y zona horaria por sucursal
- (este archivo) docs: resultado de la estandarización fase 2 en la veterinaria

## Verificación (cifras reales)

- `./build.sh build`: 0 errores (avisos preexistentes). `./build.sh test` (Testcontainers): **72/72** (fase 1: 52). Nuevas: 8 de
  permisos (incluye recorrer las 341 rutas: sin sesión → 401 `UNAUTHENTICATED` en cada una no pública; rol sin permisos → 403
  `FORBIDDEN` en cada una con permiso; la verificación de arranque falla con una ruta sin clasificar), 5 de auditoría (login correcto y
  fallido, cliente con antes/después, `UPDATE`/`DELETE`/`TRUNCATE` rechazados en clínica y plataforma, cambio de roles y permiso propio),
  5 del reloj en el límite de medianoche (Lima vs Madrid, cambio de mes/año, zona inválida, conversión a UTC) y 2 de zona/salud.
- Simulación del paso de CI del backend (SDK en Docker, `-c Release`, `VET_TEST_DB` contra un PostgreSQL 16 aparte): **72/72**.
- Frontends en una copia aparte (sin tocar `vet_web_dev`), con `npm ci` limpio: lint y build correctos en las tres; la app conserva
  sus avisos preexistentes, ninguno en archivos nuevos; `tsc --noEmit` limpio.
- Nginx: `nginx -t` correcto y prueba con upstreams de mentira: `vet-app /api/auth/login`, `/api/auth/refresh`, `/api/platform/*` → 404;
  `/coryvet/api/auth/login` → app (BFF); `/api/health/ready` → backend; `vet-admin` todo al panel; `vet.gaedet.com /api/public/plans`
  → backend y `/api/auth/login` → 404.
- En vivo contra `vet_pg_dev` (API en un contenedor aparte): las migraciones pasaron los roles existentes de `coryvet` a código + nombre
  + permisos y la sucursal a `America/Lima`; `/health/ready` 200; admin con 38 permisos en `/me`; un cajero recibe 200 en `/api/sales`
  y 403 `FORBIDDEN` en `/api/audit-logs`, `/api/reports/graphql`, `/api/roles` y `/api/cash-sessions/history`; sin sesión 401
  `UNAUTHENTICATED`; `audit_logs` registró `auth.login` del admin, `user.created` y `auth.login` del cajero con IP y sucursal;
  `UPDATE`, `DELETE` y `TRUNCATE` sobre `audit_logs` fallan con «audit_logs es solo de anexado».

## Estado del entorno

- `vet_pg_dev` estaba detenido; se levantó para la verificación y se volvió a detener (migraciones aplicadas, usable).
- Quedó en la base de desarrollo un usuario de verificación **deshabilitado** `caja.f2@coryvet.local` (empleado #3) y sus eventos de
  auditoría (no se pueden borrar, por diseño; el usuario no se puede eliminar porque su empleado tiene sucursal activa).
- La API, los upstreams de prueba de Nginx y el PostgreSQL de CI que levanté están detenidos y eliminados. `vet_web_dev` no se tocó.

## No verificado

- El workflow en GitHub Actions (no hay push); se simuló localmente cada paso.
- Pantallas nuevas (roles, registro de actividad, sucursales) y el menú por permisos **no se probaron en un navegador**: solo compilan y
  pasan lint. Falta la revisión visual (375/768/1366 px, teclado, contraste).
- El despliegue completo con `docker compose` (servicios `admin` y `public` nuevos) no se levantó entero.
- Eventos de soporte (`support.session_started`, `impersonated_by`) cubiertos por código y por la columna, sin prueba automatizada propia.

## Pendiente

- Revisar con negocio la decisión 4 (`ROLE_USER`) y la 6 (lo que ve cada rol en el menú) y, si hace falta, ajustar los roles semilla.
- Auditar también inventario (ajustes, compras, transferencias) y lo clínico (historia, recetas); exportar el registro y su retención.
- Fechas de negocio a UTC + ids UUID (ADR 0003 §8), en una fase propia.
- Efecto inmediato de un cambio de permisos (hoy hasta 15 min).
- Si se confirma que el navegador nunca usa `/api` directo en `vet-app`, cerrar también el resto de `/api` de negocio en Nginx.
