# Autorización: permisos, roles editables y mapa de endpoints

ADR 0003 §6. Quién puede hacer qué en la API de la veterinaria, y cómo se refleja en la pantalla.

## Piezas

| Pieza | Dónde | Qué hace |
|---|---|---|
| Catálogo de permisos | `backend/src/VetSaas/Shared/Infrastructure/Security/Permissions.cs` (`Permissions`) | Códigos `modulo.accion` (`sales.manage`, `audit.view`…) con grupo y texto para la pantalla. Es la única lista. |
| Roles semilla | mismo archivo (`SystemRoles`) | Los 10 roles del antiguo enum `RoleName` (`ROLE_ADMIN`, `ROLE_CASHIER`…) con los permisos que reproducen lo que cada uno podía hacer. |
| Roles de la clínica | tabla `roles` de cada schema (`code`, `name`, `description`, `is_system`, `permissions text[]`) | Editables desde **Configuración → Roles y permisos**. Los propios tienen código `ROLE_X_<NOMBRE>`. |
| Mapa de endpoints | `Security/EndpointAccessMap.cs` | Cada ruta `"MÉTODO /patrón"` es `Public`, `Platform`, `Authenticated` o `Need(permiso…)` (basta uno). |
| Filtro común | `Security/EndpointAccessGuard.cs` (`Enforce`, llamado desde `TenantMiddleware`) | Aplica el mapa a cada petición: 401 sin sesión, 403 `FORBIDDEN` sin el permiso, 403 a un token de plataforma en rutas de clínica. |
| Alcance por sucursal | `Security/BranchScope.cs` (`IBranchScope`, `BranchFilter`, `InBranches`) | Sobre qué sucursales puede leer o escribir el usuario de la sesión (ver «Alcance por sucursal»). |
| Verificación de arranque | `EndpointAccessGuard.Verify`, `FeatureGateGuard.Verify` y `BranchScopeGuard.Verify` (al final de `Program.cs`) | **La API no arranca** si una ruta no está en el mapa, si el mapa nombra una ruta que no existe, si usa un permiso que no está en el catálogo o si una ruta de plataforma no tiene política. Igual con `FeatureGateMap` (módulos del plan) y con un endpoint que reciba una sucursal sin pasar por `IBranchScope`. |

## Permisos efectivos

- Unión de los permisos de los roles del usuario (`RolePermissions.Effective`). El administrador (`ROLE_ADMIN`) tiene **siempre todos**
  y no se edita (evita que una clínica se quede sin acceso); tampoco se puede quitar el último administrador activo.
- Viajan en el JWT (claim `permissions`, separado por comas) y en `GET /api/auth/me` (`permissions: string[]`). Un cambio de permisos
  o de roles vale **desde el siguiente token** (renovación ≤ 15 min o nuevo login); la desactivación de un usuario sigue siendo inmediata.
- La impersonación del soporte genera el token con los permisos efectivos del usuario suplantado.

## Frontend

- `veterinarysystemfront/src/config/permissions.ts`: constantes `PERM`, `need(...)`, `hasAny(...)` y `usePermissions()`.
- El menú (`config/navigation.ts`), el inicio, las tarjetas de Configuración (`config/settings.ts`), preferencias, catálogos y el
  selector «todas las sucursales» se muestran según permisos, nunca por nombre de rol. Ocultar no protege: la API decide.
- Consecuencia: un rol ve en el menú todo lo que la API le deja usar. Si una clínica quiere que el cajero no vea la agenda, le quita
  `appointments.view` a su rol.

## Agregar un endpoint

1. Mapear la ruta en su módulo.
2. Clasificarla en `EndpointAccessMap.Rules` con la clave exacta `"MÉTODO /patrón"` (sin barra final; `*` si acepta cualquier método).
3. Si es de negocio, `Need(P.<Permiso>)`. Si el permiso no existe, declararlo en `Permissions` (y en `All`), decidir qué roles semilla
   lo traen y agregarlo a `PERM` del frontend.
4. Si el módulo es vendible, cubrirlo en `FeatureGateMap`.
5. `./build.sh test`: `PermissionsTests` recorre todas las rutas (sin sesión → 401; rol sin permisos → 403 en cada ruta con permiso).

## Alcance por sucursal

Tener el permiso no basta: además, **toda sucursal que llegue en una petición** (ruta, query o cuerpo: `branchId`, `…BranchId`,
`branchIds`) **pasa por el servicio de alcance** `IBranchScope` (`Shared/Infrastructure/Security/BranchScope.cs`). Es el único sitio
que decide sobre qué sucursales trabaja el usuario.

- **Sucursales del usuario**: las asignadas y activas de su empleado (`employee_branches.active`). Quien tiene `branches.manage`
  (el administrador de la clínica) abarca **todas las de la clínica**. Se leen de la base en cada petición: quitar una sede a un
  empleado vale de inmediato, aunque su token siga vivo.
- **Se pide una sucursal** → debe ser suya; si no, 403 `FORBIDDEN` (el cuerpo es el genérico; el motivo va al registro).
- **Se pide «Todas»** (UUID nulo, o nada con una sesión sin sucursal) → solo con **más de una sucursal** y el permiso de la vista
  consolidada (`settings.branch` o `branches.manage`, los mismos que pide el selector del frontend); si no, 403. Devuelve **solo
  sus sucursales** (el administrador, toda la clínica sin filtro).
- **No se pide nada** → la sucursal de la sesión (que también debe seguir siendo suya).
- `POST /api/auth/select-branch` con «Todas» usa la misma regla (`CanSeeAllAsync`).

Métodos (cada endpoint usa uno según lo que hace):

| Método | Para | Sin sucursal |
|---|---|---|
| `FilterAsync(branchId)` | listados y operaciones de datos de una sucursal (ventas, caja, agenda, atenciones, hospitalización, cirugía, laboratorio, peluquería, inventario, kardex, personal, usuarios, reportes) | la de la sesión; «Todas» con la regla de arriba |
| `ReferenceAsync(branchId)` | catálogos de referencia para elegir (laboratorios, quirófanos, servicios y productos en buscadores, selector de personal) y el registro de actividad | todas las del usuario, sin exigir el permiso del consolidado (nunca salen de sus sedes) |
| `RequireAsync(branchId)` | una sola sucursal obligatoria (caja activa, preferencias de una sucursal, personal por rol) | la de la sesión; sin sesión, 400 |
| `EnsureAsync(ids)` | cuerpos que traen una o varias sucursales (crear venta, abrir caja, compras, traslados —origen **y** destino—, ajustes, citas, recepción, jaulas, empleados y productos con sus sucursales, activación de servicios, vehículos) | — |

El resultado es un `BranchFilter`; los servicios filtran con `query.InBranches(filtro, x => x.BranchId)` (para «Todas» restringida
filtra por la lista de sucursales del usuario). Las operaciones «en todas las sucursales» (desactivar/restaurar un empleado o un
producto sin sucursal) tocan solo las sucursales del alcance. Al editar un servicio clínico, las sucursales fuera del alcance conservan
su estado (pedir cambiarlas responde 403). En GraphQL de reportes la regla se aplica en `ReportsService` (las `branchIds` pedidas deben
ser del usuario; sin ninguna, la sesión o «Todas») y el error sale con `extensions.code = FORBIDDEN`.

**Agregar un endpoint que reciba una sucursal**: pedir `IBranchScope` en el manejador y usar el método que corresponda. Si no,
`BranchScopeGuard.Verify` **impide arrancar la API** (detecta por reflexión los parámetros y las propiedades del cuerpo con sucursal). Si
el alcance lo aplica el servicio, declararlo con su motivo en `BranchScopeGuard.Delegated`. Las rutas públicas (portal) no tienen
usuario y quedan fuera. `BranchScopeTests` recorre todos los endpoints con sucursal por ruta o query: con la sede propia no da 403 y con
una ajena sí.

Fuera de este alcance (pendiente): los endpoints que trabajan sobre **un registro por id** (`GET /api/sales/{id}`, cerrar una caja,
editar una jaula, crear una hospitalización con una jaula o una solicitud con un laboratorio…) no comparan aún la sucursal del registro
con la del usuario.

## Diferencias deliberadas con las reglas por rol anteriores

- `GET /api/employees/by-roles` ahora lo puede usar cualquiera con `employees.view` (antes solo algunos roles; todos podían ya listar
  empleados por otra ruta).
- Escribir categorías de productos pide `inventory.manage` (antes bastaba haber iniciado sesión); borrarlas en duro, `inventory.delete`.
- Todo lo demás reproduce exactamente lo que cada rol podía hacer (comparado ruta por ruta con el volcado de las reglas viejas).

## Proxy

`nginx/nginx.conf`: en `vet-app` las rutas `/api/auth/*` y `/api/platform/*` responden 404; el login y la renovación pasan por el BFF
de Next (`/<clínica>/api/auth/*`) que llama al backend por la red interna. En `vet-admin` todo el host va al panel (su BFF), sin ninguna
ruta del backend abierta. En `vet.gaedet.com` solo `/api/public/*` llega al backend.
