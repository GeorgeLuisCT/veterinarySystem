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
5. **Traslados de inventario** (decisión de negocio del orquestador, por delegación del Responsable, segunda entrega): el **origen**
   debe ser una sede del usuario (403 si no); el **destino**, cualquier sucursal de la clínica (404 si no existe; las sucursales no
   tienen estado activo/inactivo). No hay paso de «recepción en destino»: el traslado se aplica en el acto en ambas sedes, así que la
   regla «recibir exige la sede de destino» no tiene hoy dónde aplicarse (anotada en `docs/autorizacion.md` para cuando exista).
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

## Segunda entrega: registros por id (404)

12. **Un mapa y un filtro**: `BranchRecords` (`Shared/Infrastructure/Security/BranchRecords.cs`) declara, por tipo de registro, cómo
    leer su sucursal (17 tipos: venta, caja, jaula, hospitalización —por la jaula—, cita, atención, atención clínica, solicitud y examen
    de laboratorio —por el laboratorio—, peluquería, orden quirúrgica —quirófano o, sin él, la atención—, informe quirúrgico,
    movimiento de inventario —origen **o** destino—, empleado y usuario —sedes activas; dado de baja en todas, cuentan todas—,
    laboratorio y quirófano), qué rutas con id (de ruta o `?id=`) los usan y qué propiedades del cuerpo los referencian.
    `BranchRecordFilter` se aplica a **todos** los endpoints de los módulos (se cuelgan de un grupo sin prefijo en `MapModules`; las
    18 funciones `Map…Endpoints` pasan a recibir `IEndpointRouteBuilder`) y va **antes** de la validación del cuerpo. Llama a
    `IBranchScope.EnsureRecordAsync`: registro de otra sede → **404 `NOT_FOUND`**, el mismo que si no existiera. Referencias del cuerpo
    (jaula, laboratorio, quirófano —también `OperationRoomId` de la orden quirúrgica—, atención, cita, orden, caja, venta…) → 404.
13. **Difícil de olvidar**: `BranchRecordGuard.Verify` (en `Program.cs`) **impide arrancar** si un id de ruta, el `id` de la query o
    una propiedad `…Id` de un cuerpo no está clasificado como registro de una sucursal o de toda la clínica (con motivo). Al
    clasificar salieron todos los ids de los cuerpos (≈60 nombres): personal citado (vendedor, veterinario…), clientes, pacientes,
    catálogos, tesorería y trabajo de campo quedan como de toda la clínica; `ServiceItemId` de una venta lo valida ya `SaleService`
    (el cargo debe ser de la sede de la venta).
14. **Productos**: un producto se vincula a **todas** las sedes al crearse (activo solo en las elegidas), y el listado los muestra en
    todas; por eso el detalle **no** responde 404, pero `GET /api/products/get` y `POST /api/products/by-ids` muestran solo las
    existencias de las sedes del usuario (el total pasa a ser la suma de esas sedes).
15. **Empleados** (tercera entrega, decisión del orquestador por delegación del Responsable): un empleado es de las sedes donde está
    **activo** (un vínculo inactivo cuenta como «ninguna sede»). `get`, `update`, `hard-delete`, `soft-delete`, `restore` y las rutas
    de usuario (`/api/user/{userId}`) responden 404 si el empleado no está activo en ninguna sede del usuario; `branches.manage` puede
    siempre. Así un gerente no puede activar en su sede a personal de otra sede (equivale a darle acceso). Las listas de personal
    (también la de inactivos), el buscador y la lista de usuarios muestran solo a quien está activo en alguna sede del usuario.
    Consecuencia anotada en `docs/autorizacion.md`: si el gerente da de baja a un empleado en su única sede, solo el administrador lo
    reactiva.
16. **Hospitalizaciones** (tercera entrega): `POST /api/hospitalizations` respondía con la **jaula**; ahora responde con la
    hospitalización (`HospitalizationResponse`, 201). El modal de ingreso del tablero de jaulas (`new-hospitalization-modal.tsx`) usaba
    la jaula devuelta para refrescar la tarjeta: ahora la vuelve a leer con `CageService.getById(created.cageId)`; el modal de derivación
    no usaba la respuesta. El segundo «error» (`GET /api/hospitalizations/{id}` con 404 sin servicio clínico) **no existía**: el 404 que
    vi en la segunda entrega venía de pedir la hospitalización con el id de la jaula que devolvía el alta. Se dejó una prueba que lo
    confirma (alta sin servicio clínico → `GET` 200).

## Commits

- `19f74e4` fix(api): alcance por sucursal único con IBranchScope en todos los endpoints
- `1542bf2` test(api): alcance por sucursal con PostgreSQL real
- `6f855e3` docs: alcance por sucursal (IBranchScope) en autorización y CLAUDE.md
- `f16197d` docs: resultado de la fase 4b (alcance por sucursal) en la veterinaria
- `25a3566` fix(api): registros por id de otra sede responden 404 (BranchRecords)
- `20f3958` feat(api): traslados con origen del usuario y destino en cualquier sede
- `b8dda7a` test(api): registros por id, referencias y traslados por sede con PostgreSQL real
- `e8b5237` docs: registros por id con 404 por sede y regla de traslados
- `6348cf8` docs: resultado de la fase 4b con registros por id y traslados
- `619bc0b` fix(api): un gerente no activa en su sede a un empleado de otra sede
- `eccae79` fix(clinica): el alta de hospitalización devuelve la hospitalización
- `94773ad` test(api): activación de empleados por sede y alta de hospitalización
- la documentación de la tercera entrega, en el commit siguiente.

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

Segunda entrega:

- `./build.sh build`: 0 errores. `./build.sh test`: **101/101** en 52 s (+6 en `BranchRecordTests.cs`, parte de `BranchScopeTests`).
  - Recorrido: un rol con todos los permisos menos `branches.manage` y solo la sede A, contra registros creados en B (jaula, caja,
    atención, atención clínica, hospitalización, cita, empleado): **todas** las rutas con id de esos tipos (más de 25, lectura y
    escritura, incluidos `DELETE`, `PATCH` con cuerpo inválido y rutas hijas) → 404 `NOT_FOUND`; después la jaula sigue existiendo y el
    empleado sigue activo en su sede; el administrador las lee (200).
  - Gerente con A y B: sus registros de A (jaula, atención, atención clínica, hospitalización, cita, caja, empleado) → 200; jaula,
    hospitalización y empleado de C → 404; id inexistente → el mismo 404.
  - Referencias: hospitalizar en una jaula de B, atención clínica de una atención de B, atención desde una cita de B → 404 y nada se
    crea; con la atención propia el control deja pasar.
  - Traslados: usuario solo de A traslada de A a C → 200; origen B → 403; destino inexistente → 404. El movimiento lo ven A y C (200) y
    B no (404). Usuario de B ve el producto (vinculado a las 3 sedes) solo con la existencia de B.
  - `BranchRecordGuard` pasa con las rutas reales y falla con `GET /api/sin-clasificar/{id:guid}` y con un cuerpo con `KennelId`.
  - La consulta de sucursal de los 17 tipos se ejecuta en PostgreSQL real.

Tercera entrega:

- `./build.sh test`: **103/103** en 47 s (+2). Las pruebas de alcance reutilizan un usuario por rol y sedes: con usuarios nuevos en
  cada prueba se llegaba al tope de 20 usuarios activos de la prueba gratis y fallaba `PermissionsTests`.
  - Empleado solo de C: no aparece para un gerente de A (activos ni inactivos) ni para uno de A y B (inactivos de B), ni en el
    buscador; activarlo o desactivarlo en A → 404 y el vínculo sigue inactivo. Empleado de A: el gerente de A y B lo activa en B (200).
    Dado de baja en A y B, desaparece para el gerente de A y reactivarlo → 404. El administrador activa al de C en A (200) y lo ve.
  - Alta de hospitalización sin servicio clínico: 201 con el `id` de la hospitalización (el de la base), `cageId`, `animalId`, estado
    `ADMITTED`; `GET /api/hospitalizations/{id}` → 200.
- Frontend compilado en una copia aparte (`npm ci` fuera de `veterinarysystemfront`): `tsc --noEmit` sin errores, eslint sin avisos en
  los dos archivos tocados y `next build` correcto.

## No verificado / pendiente

- **Registros por id con datos reales de cada tipo**: el recorrido crea jaula, caja, atención, atención clínica, hospitalización, cita y
  empleado; ventas, solicitudes de laboratorio, peluquería, órdenes/informes quirúrgicos y usuarios se cubren por el mapa (misma
  ruta del filtro) y por la prueba que ejecuta su consulta de sucursal, no con un registro creado en otra sede.
- **Navegador**: no se probó el ingreso a hospitalización desde el tablero de jaulas ni la pantalla de personal con un gerente.
- **Navegador**: no se probó a mano. Revisar con un usuario de una sede y otro de dos sedes (con y sin `settings.branch`): agenda,
  historial de ventas y de caja en «Todas», traslados entre sedes (origen propio, destino cualquiera), selector de laboratorio en el consultorio.
- No se levantó la API contra `vet_pg_dev`: la verificación de arranque y las reglas se ejercitan en las pruebas (la fábrica de pruebas
  arranca `Program` completo).
- Frontend de traslados: el selector de destino podría ofrecer solo las sedes del usuario; la API ya acepta cualquier sede de la
  clínica (no se revisó la pantalla).
