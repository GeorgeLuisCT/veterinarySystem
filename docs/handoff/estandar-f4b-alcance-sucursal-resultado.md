# Fase 4b (veterinaria): alcance por sucursal — resultado

Rama `feat/dotnet-backend` (sin push). Corrige lo anotado en «No verificado» de la fase 4: los listados y las escrituras tomaban la
sucursal del parámetro de la petición sin comprobar que el usuario la tuviera asignada, y «Todas las sucursales» solo pedía tener más
de una sede (el permiso lo exigía solo el frontend).

## Decisiones

1. **Un único servicio**: `IBranchScope` (`backend/src/VetSaas/Shared/Infrastructure/Security/BranchScope.cs`), con alcance de la
   petición y lectura de la base en cada petición (quitar una sede a un empleado vale de inmediato).
   - Sucursales del usuario: `employee_branches` activas de su empleado. **Administrador = quien tiene `branches.manage`**: toda la
     clínica. Se eligió el permiso y no el código `ROLE_ADMIN` porque la regla del proyecto prohíbe comparar nombres de rol; en los
     roles semilla solo el administrador lo tiene. Un rol propio con `branches.manage` (puede crear y editar cualquier sucursal) también
     abarca toda la clínica.
   - Sucursal pedida ajena → 403 `FORBIDDEN`. El cuerpo del 403 es el genérico de siempre (`ForbiddenException.ClientMessage`); el
     motivo concreto queda en el registro.
   - «Todas» (UUID nulo, o nada con sesión sin sucursal) → más de una sucursal **y** `settings.branch` o `branches.manage` (los mismos
     permisos que usa el selector del frontend). Devuelve solo las sucursales del usuario (`BranchFilter.Restrict`); el administrador,
     sin filtro (como antes).
   - Nada pedido → la sucursal de la sesión (verificada contra las asignadas).
2. **Cuatro modos** según el endpoint: `FilterAsync` (datos de sucursal), `ReferenceAsync` (catálogos para elegir y registro de
   actividad: sin sucursal = todas las del usuario, sin exigir el permiso del consolidado, para no romper pantallas que listan
   laboratorios o buscan personal/servicios/productos sin sucursal), `RequireAsync` (una sucursal obligatoria) y `EnsureAsync`
   (cuerpos). Los servicios reciben `BranchFilter` en vez de `Guid?` y filtran con `InBranches(...)`.
3. **Difícil de olvidar**: `BranchScopeGuard.Verify` corre al arrancar (junto a los otros guardias de `Program.cs`) y detecta por
   reflexión todo manejador con un parámetro `branchId`/`…BranchId`/`…BranchIds` o un cuerpo con esas propiedades (hasta dos niveles);
   si no pide `IBranchScope` ni figura en `BranchScopeGuard.Delegated` (con su motivo), la API no arranca. Las rutas públicas quedan
   fuera. Además una prueba recorre todos los endpoints con sucursal por ruta/query.
4. **`select-branch` «Todas»** usa la misma regla (`CanSeeAllAsync`): ahora también exige el permiso. La prueba existente que pasaba a
   «Todas» con un recepcionista se cambió a un gerente y se agregó el caso del recepcionista con dos sedes → 403.
5. **Traslados de inventario**: origen **y** destino deben ser sucursales del usuario (regla tal cual; el administrador las tiene todas).
   Si el negocio quiere que una sede envíe stock a otra que no administra, es una decisión aparte.
6. **«En todas las sucursales»** al desactivar/restaurar un empleado o un producto toca solo las sucursales del alcance. Al editar un
   servicio clínico, las sucursales fuera del alcance conservan su estado (si la petición pide cambiarlas, 403).
7. **Listado de productos**: el desglose de existencias por sucursal y el total se limitan a las sucursales del filtro.
8. **Agenda (`GET /api/appointments`)**: no tenía ningún filtro de sucursal (devolvía las citas de todas las sedes). Ahora acepta
   `branchId` y aplica `FilterAsync` (sin parámetro: la sede de la sesión). La pantalla no cambia: ya trabaja con la sede elegida.
9. **Registro de actividad**: `ReferenceAsync`; el administrador sigue viendo todo (incluidos los eventos sin sucursal); un usuario
   restringido con `audit.view` ve solo los eventos de sus sucursales.
10. **Reportes GraphQL**: `ReportsService` exige que las `branchIds` pedidas sean del usuario; sin ninguna, la sede de la sesión o
    «Todas» con la regla. El error sale con `extensions.code = FORBIDDEN` (se agregó el código al filtro de errores). `branchIds` con el
    UUID nulo cuenta como «sin sucursal».
11. Frontend: **sin cambios**. Lo que manda ya coincide con la regla (sede elegida, o nada en «Todas» y solo en rutas consolidadas con
    permiso).

## Inventario

**Por ruta o query** (33; los recorre `Cada_endpoint_con_sucursal_por_parametro_rechaza_una_sede_ajena`):

| Endpoint | Modo |
|---|---|
| `GET /api/sales`, `/sales/pending`, `/sales/billable-items` (3 adaptadores) | Filter |
| `GET /api/cash-sessions/history` · `GET /cash-sessions/active` | Filter · Require |
| `GET /api/appointments` (nuevo parámetro), `/attentions`, `/clinical-attentions` | Filter |
| `GET /api/cages`, `/hospitalizations`, `/surgical-orders`, `/surgical-reports`, `/laboratory-requests`, `/grooming-sessions` | Filter |
| `GET /api/inventory-movements`, `/inventory-movements/kardex-history`, `GET /api/products` | Filter |
| `DELETE /api/products/soft-delete`, `PUT /products/restore`, `DELETE /api/employees/soft-delete`, `PUT /employees/restore` | Filter |
| `GET /api/employees`, `GET /api/user/list` | Filter |
| `GET /api/clinical-services` (sin parámetro: antes `user.BranchId ?? todas`) | Filter |
| `GET /api/laboratories`, `/operating-rooms`, `/employees/quick-search`, `/products/quick-search`, `/clinical-services/quick-search` | Reference |
| `GET /api/audit-logs` | Reference |
| `GET /api/preferences/effective` | Ensure |
| `GET/PUT/DELETE /api/branches/{branchId}/preferences…` | Require |
| `GET /api/employees/by-roles` (sede de la sesión) | Require |

**Por cuerpo** (`EnsureAsync`): `POST/PUT /api/sales`, `POST /api/cash-sessions`, `POST /api/inventory-movements/purchase`,
`/transfer` (origen y destino), `/adjustment`, `POST /api/employees/create` y `POST /api/products/create` (`branchIds`),
`POST /api/appointments/clinical|grooming|surgical`, `POST /api/attentions`, `POST/PUT /api/cages`,
`PATCH /api/clinical-services/branch-activation`, `POST/PUT /api/fieldwork/vehicles` (`homeBranchId`), `PUT /api/branches/{id}`.

**Delegados al servicio** (`BranchScopeGuard.Delegated`): `POST /api/auth/select-branch`, `POST/PUT /api/clinical-services`.

**GraphQL**: `reportsDashboard` y `reportCollection` (`ReportsService.FiltersAsync`).

**Fuera** (sin usuario): `POST /api/public/appointments/request` y demás rutas del portal público.

**Clínica entera por diseño** (no filtran por sucursal): `GET /api/branches` (nombres de las sedes para los selectores), clientes,
pacientes, proveedores, catálogos, historia clínica.

## Commits

- `19f74e4` fix(api): alcance por sucursal único con IBranchScope en todos los endpoints
- `1542bf2` test(api): alcance por sucursal con PostgreSQL real
- `6f855e3` docs: alcance por sucursal (IBranchScope) en autorización y CLAUDE.md
- este documento, en el commit siguiente.

## Verificación (cifras reales)

- `./build.sh build src/VetSaas/VetSaas.csproj`: 0 errores; las 14 advertencias son de archivos no tocados (nulabilidad de entidades,
  `SqlQueryRaw`, `BranchClock`).
- `./build.sh test` con PostgreSQL real (Testcontainers): **95/95** en 38 s (antes 88: +6 de `BranchScopeTests`, +1 de
  `AllBranchesSelectionTests`).
  - Gerente con una sede (A): `GET /api/sales?branchId=A` 200; con B → 403; `cash-sessions/history`, `cash-sessions/active` y
    `cages` de B → 403; «Todas» (UUID nulo) → 403. Escritura: crear jaula en B, abrir caja en B y cambiar preferencias de B → 403, y
    en la base quedan 0 jaulas «Ajena»; crear jaula en A → 201.
  - Gerente con A y B: jaulas de B → 200 (sin las de A); C → 403; «Todas» → 200 con las jaulas de A y B y **sin** la de C; sesión sin
    sucursal → igual. Recepcionista con A y B: B → 200; «Todas» o sesión sin sucursal → 403.
  - Administrador: C → 200 con su jaula; «Todas» incluye la de C.
  - GraphQL: `branchIds: [A]` sin errores; `[B]` → `errors[0].extensions.code = FORBIDDEN`.
  - Recorrido: los **33** endpoints con sucursal por ruta/query, con un rol con todos los permisos menos `branches.manage` y una sede:
    con su sede ninguno da 403; con la ajena, los 33 dan 403 `FORBIDDEN`.
  - `BranchScopeGuard.Verify` pasa con las rutas reales y falla con un endpoint falso `GET /api/sin-alcance(Guid? branchId)`.
  - Las pruebas reutilizan las sucursales de la clínica (`TestSupport.BranchesAsync`): la prueba gratis admite 3.
- Frontend: sin cambios, no se compiló.

## No verificado / pendiente

- **Registros por id**: los endpoints que trabajan sobre un registro (`GET /api/sales/{id}`, editar o cerrar una caja, `PUT /api/cages/{id}`
  sobre una jaula de otra sede, crear una hospitalización con una jaula ajena, una solicitud con un laboratorio ajeno, activar pruebas
  de un laboratorio ajeno, `PUT /api/sales/{id}` sobre una venta de otra sede…) no comparan todavía la sucursal del registro con las del
  usuario. Es el siguiente paso natural (mismo servicio: `EnsureAsync(registro.BranchId)`).
- **Navegador**: no se probó a mano. Revisar con un usuario de una sede y otro de dos sedes (con y sin `settings.branch`): agenda,
  historial de ventas y de caja en «Todas», traslados entre sedes (ahora exigen ambas), selector de laboratorio en el consultorio.
- No se levantó la API contra `vet_pg_dev`: la verificación de arranque y las reglas se ejercitan en las pruebas (la fábrica de pruebas
  arranca `Program` completo).
- Traslados a una sede que el usuario no tiene: hoy 403 (regla tal cual). Si el negocio quiere permitirlos, decidirlo aparte.
