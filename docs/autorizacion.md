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
| Alcance por sucursal | `Security/BranchScope.cs` (`IBranchScope`, `BranchFilter`, `InBranches`) y `Security/BranchRecords.cs` (registros por id) | Sobre qué sucursales puede leer o escribir el usuario de la sesión, y qué registros puede abrir por id (ver «Alcance por sucursal»). |
| Verificación de arranque | `EndpointAccessGuard.Verify`, `FeatureGateGuard.Verify`, `BranchScopeGuard.Verify` y `BranchRecordGuard.Verify` (al final de `Program.cs`) | **La API no arranca** si una ruta no está en el mapa, si el mapa nombra una ruta que no existe, si usa un permiso que no está en el catálogo o si una ruta de plataforma no tiene política. Igual con `FeatureGateMap` (módulos del plan), con un endpoint que reciba una sucursal sin pasar por `IBranchScope` y con un id (de ruta, query o cuerpo) sin clasificar en `BranchRecords`. |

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
| `EnsureAsync(ids)` | cuerpos que traen una o varias sucursales (crear venta, abrir caja, compras, traslados —solo el origen, ver abajo—, ajustes, citas, recepción, jaulas, empleados y productos con sus sucursales, activación de servicios, vehículos) | — |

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

### Registros por id y referencias del cuerpo

Todo endpoint que trabaja sobre **un registro por id** (ventas, cajas, jaulas, hospitalizaciones, citas, atenciones, atenciones
clínicas, solicitudes de laboratorio, peluquería, órdenes e informes quirúrgicos, movimientos de inventario, empleados, usuarios)
compara la sucursal del registro con las del usuario. Si no es suya responde **404 `NOT_FOUND`**, igual que si no existiera (no 403,
para no revelar que el registro existe en otra sede). Lo mismo con las **referencias del cuerpo** a un registro de una sucursal:
jaula, laboratorio, quirófano, atención, atención clínica, cita, orden quirúrgica, caja, venta u hospitalización de otra sede → 404.

- **Un solo mapa**: `BranchRecords` (`Shared/Infrastructure/Security/BranchRecords.cs`). Cada tipo de registro dice cómo leer su
  sucursal (la hospitalización por su jaula, la solicitud de laboratorio por su laboratorio, la orden quirúrgica por su quirófano o, si
  no tiene, por la atención que la originó, el movimiento de inventario por su origen **o** su destino, el empleado por sus sedes
  activas, el usuario por las de su empleado). `Routes` asocia cada ruta con id a su tipo (gana el prefijo más largo; un id hijo,
  como `/api/sales/{id}/details/{detailId}`, queda cubierto por el padre y el servicio comprueba que le pertenezca) y `References`
  las propiedades del cuerpo (`CageId`, `LaboratoryId`, `OperatingRoomId`, `AttentionId`, …).
- **Se aplica solo**: `BranchRecordFilter` es un filtro común a todos los endpoints de los módulos (`MapModules` los cuelga de un
  grupo sin prefijo) y va **antes** de la validación del cuerpo, así que la respuesta para un registro ajeno es siempre la misma.
  Llama a `IBranchScope.EnsureRecordAsync`. Un registro sin sucursal (o inexistente) pasa y el servicio responde como siempre; el
  administrador (`branches.manage`) abarca toda la clínica. Rutas públicas y de plataforma quedan fuera.
- **De toda la clínica** (no se comprueban, con su motivo en `ClinicWideRoutes`/`ClinicWideReferences`): clientes, pacientes y su
  historia, recordatorios, proveedores, cuentas por pagar y de tesorería, catálogos, roles, planes, plantillas, exámenes y servicios
  (su activación por sede sí pasa por `IBranchScope`), trabajo de campo, personal citado en un cuerpo (vendedor, veterinario…) y el
  **catálogo de productos**: un producto se vincula a todas las sedes (activo o no en cada una), así que su detalle no responde 404,
  pero `GET /api/products/get` y `POST /api/products/by-ids` muestran **solo las existencias de las sedes del usuario**.
- **Imposible olvidarlo**: `BranchRecordGuard.Verify` **impide arrancar la API** si un id de ruta, el `id` de la query o una
  propiedad `…Id` de un cuerpo no está clasificado (registro de una sucursal o de toda la clínica). Al agregar un endpoint o un campo
  con un id nuevo: clasificarlo en `BranchRecords`.
- Pruebas (`BranchRecordTests.cs`, PostgreSQL real): recorre todas las rutas con id de los tipos creados en otra sede (404 en cada
  una, también al escribir, y nada cambia), registro propio con dos sedes, referencias del cuerpo, traslados, la verificación de
  arranque y que la consulta de sucursal de cada tipo se traduce a SQL.

### Empleados y usuarios por sede

Decisión del orquestador (por delegación del Responsable): un empleado **es de las sedes donde está activo** (se crea vinculado a todas
las sedes e inactivo en las no elegidas, así que un vínculo inactivo no cuenta). Activar o restaurar a un empleado en una sede equivale
a darle acceso a ella, por eso:

- `PUT /api/employees/restore` y `DELETE /api/employees/soft-delete` (como `get`, `update`, `hard-delete` y las rutas de
  `/api/user/{userId}`) exigen que el empleado **ya esté activo en alguna sede del usuario**; si no, 404. Quien tiene
  `branches.manage` puede siempre. La sucursal donde se activa pasa además por `IBranchScope` (403 si no es del usuario).
- Las listas de personal (`GET /api/employees`, también con `active=false`), el buscador (`quick-search`) y la lista de usuarios
  muestran solo a quien está activo en alguna sede del usuario. Un gerente con dos sedes ve como «inactivo» en una sede al empleado
  activo en su otra sede y puede activarlo allí.
- Consecuencia: si un gerente da de baja a un empleado en la única sede suya donde estaba activo, ese empleado deja de ser suyo (no
  lo ve ni lo reactiva); solo el administrador puede reactivarlo.

### Traslados de inventario

Decisión de negocio (orquestador, por delegación del Responsable): el **origen** debe ser una sede del usuario (`EnsureAsync`, 403);
el **destino** puede ser **cualquier sucursal de la clínica** (debe existir: si no, 404 «Sucursal de destino no encontrada»; las
sucursales no tienen estado activo/inactivo, así que toda sucursal existente cuenta). El traslado se aplica en el acto (salida en el
origen y entrada en el destino en la misma transacción): **no hay paso de recepción** que hoy exija la sede de destino. El movimiento
lo ven por id los usuarios del origen y del destino; los de otra sede reciben 404. Si se agrega una recepción en destino, debe exigir
que el usuario tenga esa sede (`IBranchScope.EnsureAsync(destino)`).

## Diferencias deliberadas con las reglas por rol anteriores

- `GET /api/employees/by-roles` ahora lo puede usar cualquiera con `employees.view` (antes solo algunos roles; todos podían ya listar
  empleados por otra ruta).
- Escribir categorías de productos pide `inventory.manage` (antes bastaba haber iniciado sesión); borrarlas en duro, `inventory.delete`.
- Todo lo demás reproduce exactamente lo que cada rol podía hacer (comparado ruta por ruta con el volcado de las reglas viejas).

## Proxy

`nginx/nginx.conf`: en `vet-app` las rutas `/api/auth/*` y `/api/platform/*` responden 404; el login y la renovación pasan por el BFF
de Next (`/<clínica>/api/auth/*`) que llama al backend por la red interna. En `vet-admin` todo el host va al panel (su BFF), sin ninguna
ruta del backend abierta. En `vet.gaedet.com` solo `/api/public/*` llega al backend.
