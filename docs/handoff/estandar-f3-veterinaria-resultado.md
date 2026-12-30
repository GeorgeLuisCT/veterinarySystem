# Estandarización fase 3 en la veterinaria: ids UUID v7 y fechas en UTC

ADR 0003 §5 (fechas) y §8 (identificadores). Rama `feat/dotnet-backend`, sin push. No hay usuarios reales ni producción, así que **no
se migraron datos**: las migraciones EF se rehicieron desde cero y la base de desarrollo se recreó vacía.

## Decisiones

1. **Todos los ids son UUID v7** (PK y FK `uuid`), incluidos los catálogos, las tablas puente, los DTO, las rutas (`{id:guid}`), el
   `EndpointAccessMap`, el GraphQL de reportes y los claims del JWT. La app los genera con `Ids.New()`, que es **monótono** dentro del
   proceso: ordenar por id es ordenar por creación. Una convención de EF (`UuidV7Keys`) lo asigna a toda PK `Guid` que no sea FK. Los
   `INSERT` en SQL a mano pasan el id.
2. **«Sin id»** es `null` (`Ids.Has`), nunca `0`. **«Todas las sucursales»** es `Guid.Empty`. En el frontend llega como UUID nulo y la
   app lo convierte en `""` al leer `/auth/me`, para conservar el comportamiento del `0` de antes, que era falsy.
3. **Id mal formado → 400 `BAD_INPUT`** con el campo; **id inexistente → 404**. En la ruta, el 400 lo da la ruta comodín
   `/api/{**path}` (`MalformedIdRoutes`). Por eso una petición sin sesión a una ruta con id mal formado recibe 400 y no 401.
4. **Instantes en `timestamptz` UTC** y fechas de calendario en `date`.
   - La API escribe los instantes con `Z`.
   - Un valor recibido sin zona es la hora de pared de la **sucursal de la sesión**. Sin sesión (portal público) se usa
     `App:TimeZone`, `America/Lima`.
   - Un valor con offset se convierte a UTC.
   - «Hoy», el día y el mes siguen saliendo de `IBranchClock`, que suma `ToLocal`, `DayOf`, `DayStartUtc` y `AsUtc`.
5. **Filtros por día**: van de `[DayStartUtc(desde), DayStartUtc(hasta + 1))`, con el límite superior excluido. Antes eran
   `23:59:59` o `<=` sobre la hora de pared.
6. **Reportes**: el SQL agrupa por día con `DATE(col AT TIME ZONE @reportTz)` (`ReportSql.Day`). Usa la zona de la sucursal de la
   sesión, o la zona por defecto si la sesión ve todas las sucursales.
7. **Auditoría de plataforma**: el filtro «desde/hasta» usa días en la zona por defecto.
8. **Frontend de la clínica**:
   - El cliente de API (`services/api.tsx` + `lib/instants.ts`) convierte cada instante con zona a la hora de pared de la sucursal
     elegida, sin zona. Así las pantallas siguen mostrando y enviando la hora como antes, y el backend interpreta lo enviado en esa
     misma sucursal.
   - Las fechas `YYYY-MM-DD` no se tocan.
   - El registro de actividad ya no aplica `timeZone` en `Intl`, porque convertiría dos veces.
9. **`vet-admin`** (plataforma, sin sucursal) muestra los instantes en `America/Lima` y las fechas de calendario tal cual. Antes una
   fecha sin hora pasaba por UTC y salía el día anterior.
10. **Semillas de desarrollo**: `appsettings.Development.json` agrega `Tenancy:BootstrapTenant`. Con la base vacía se crean:
    - la clínica `coryvet`, con su admin `admin@coryvet.local` / `coryvet-dev-1234`;
    - el superadmin `super@vet.local` / `superadmin-dev-1234`, que pide configurar 2FA la primera vez.

## Archivos principales

- **Backend**
  - `Shared/Domain/Ids.cs`, `GlobalUsings.cs`.
  - `Shared/Infrastructure/Persistence/UuidV7Keys.cs`.
  - `Json/JsonSetup.cs` (`UtcDateTimeConverter`, `Instants`).
  - `Time/BranchClock.cs`, `Time/Clock.cs`.
  - `Http/MalformedIdRoutes.cs`, `Http/QueryList.cs`.
  - `Program.cs` (la ruta comodín).
  - `ReportProviders.cs` (`ReportSql`, `ReportFilters`).
  - Todos los módulos: `long` → `Guid`, `_clock.Now` → `UtcNow` al guardar, filtros por día.
  - Migraciones nuevas: `Migrations/Platform/20261219212859_InitialPlatform` y `Migrations/Tenant/20261219212911_InitialTenant`.
    Las dos incluyen el trigger de anexado de auditoría.
- **Pruebas**: `VetSaas.Tests/IdsAndDatesTests.cs` (nuevo); se ajustaron las existentes a `GetGuid()` y a la sucursal Guid.
- **`veterinarysystemfront`**:
  - `src/lib/ids.ts`: `hasId`, `routeId`, `compareIds`, `NIL_UUID` y los esquemas zod de id.
  - `src/lib/instants.ts`, `src/services/api.tsx`, `src/services/api-server.ts`, `src/context/user-context.tsx`.
  - Unos 290 archivos de tipos, formularios zod, selects, rutas y comparaciones.
- **`vet-admin`**: `src/lib/types.ts`, `src/lib/api.ts`, `src/lib/format.ts`.
- **`vet-public`**: `src/components/SignupForm.tsx`.
- **Documentación**: `CLAUDE.md`, `README.md`, `docs/zona-horaria.md`.

## Commits

- `7abc0d1` feat(backend): ids UUID v7 y fechas en timestamptz UTC (ADR 0003 §5 y §8). El backend compila y pasa sus pruebas solo; los
  frontends quedaban con ids numéricos hasta el commit siguiente.
- `18f357b` feat(app): ids como texto UUID y fechas UTC mostradas en la zona de la sucursal
- `8a3922d` feat(admin,public): ids de usuarios y sucursales como UUID y fechas de calendario sin desfase
- `0d1ed15` docs: UUID v7 y UTC como reglas; semillas de desarrollo con la clínica coryvet
- Este documento, en el commit siguiente.

## Verificación (cifras reales)

- **Backend**
  - `./build.sh build`: 0 errores.
  - `./build.sh test` con Testcontainers: **84/84** en 28 s (fase 2: 72).
  - Las 12 pruebas nuevas cubren:
    - ids con versión 7;
    - 404 con un UUID inexistente, en la ruta y en la query;
    - 400 `BAD_INPUT` con el campo para `/api/treasury-accounts/123`, `/no-es-un-id`, `PUT /api/branches/42`,
      `/api/branches/1/preferences` (campo `branchId`) y `?id=17`;
    - una ruta desconocida sigue dando 404;
    - `"2026-12-19T10:30:00"` vuelve como `15:30:00Z` y en la base queda 15:30 UTC;
    - con offset `-03:00` queda `13:30Z`;
    - con la sucursal en Europe/Madrid, `10:00` queda `08:00Z`;
    - la base no tiene columnas `timestamp without time zone` ni ids numéricos;
    - pruebas unitarias de `Instants`.
- **Frontends**: se compilaron en copias aparte, con `npm ci` limpio y sin tocar `vet_web_dev`.
  - `veterinarysystemfront`: `tsc --noEmit` limpio; lint correcto (0 errores, 75 avisos preexistentes de a11y y hooks); `next build`
    correcto.
  - `vet-admin` y `vet-public`: `tsc`, lint y build correctos.
- **En vivo**: `vet_pg_dev` con la base `vet_dev` recreada; la API corrió en un contenedor aparte en el puerto 8085.
  - Las migraciones iniciales se aplicaron y se creó `coryvet` por la configuración de arranque.
  - Login del admin: `/auth/me` devuelve `userId` y la sucursal como UUID v7, con zona `America/Lima`.
  - `GET /api/document-types` devuelve UUID.
  - Se creó un cliente, una mascota (fecha de nacimiento `date` `2022-03-01`) y un servicio clínico.
  - `GET /api/customers/get?id=<uuid>` → 200; con un UUID inexistente → 404 `NOT_FOUND`; con `id=17` → 400 `BAD_INPUT` (campo `id`);
    `/api/appointments/123` y `/api/sales/abc` → 400 `BAD_INPUT`.
  - Una cita clínica enviada como `2026-12-22T10:30:00` responde `2026-12-22T15:30:00Z`. En la base queda
    `2026-12-22 15:30:00+00` (`timestamp with time zone`).
  - La caja abierta devuelve `openedAt` con `Z`.
  - `GET /api/sales`, `/sales/pending` y `/sales/billable-items` → 200.
  - Registro público `POST /api/public/signup` de una segunda clínica → 201, con `trialEndsAt` en `Z`; el login de su admin funcionó.
  - La base no tiene columnas `timestamp without time zone` ni columnas de id `bigint`/`integer` en `platform` ni en las clínicas.
- **Estado final del entorno**:
  - Se volvió a recrear `vet_dev` y se arrancó la API una vez para dejar solo las semillas: superadmin y `coryvet` con su admin.
    Se comprobó el login.
  - La API y `vet_pg_dev` quedaron detenidos. `vet_web_dev` no se tocó.

## No verificado

- **Crear una venta en vivo**: no se probó. El validador exige un ítem facturable real (servicio de una atención, producto con modo de
  venta y stock) y armar ese flujo quedó fuera del tiempo. Se probaron la caja, los listados de ventas y los ids mal formados.
- **Revisión en el navegador de la app**: no se hizo. Faltan las pantallas con fechas (agenda, caja, historia clínica, reportes), los
  selects de id, la navegación por rutas con UUID y el selector de sucursal. Que todo compile y pase lint no garantiza los formularios:
  `field.onChange` acepta cualquier tipo. Se revisaron a mano los `onValueChange` con `Number(...)` y todos eran ids, pero puede quedar
  algún `Number(...)` sobre un id en una ruta no cubierta por `tsc`.
- **Reportes GraphQL con datos reales agrupados por día**: solo se probaron con las pruebas automáticas existentes.

## Pendiente

- **«Todas las sucursales» en el selector**: `POST /auth/select-branch` con el UUID nulo responde 403, igual que antes con `0`, porque
  el backend solo admite sucursales asignadas. La opción del menú no cambia la sesión. El comportamiento es anterior a esta fase y falta
  decidir con negocio cómo debe funcionar.
- **Portal público**: una cita pedida para una sede en otra zona horaria se interpreta en `America/Lima`. Hoy todas las sedes están en
  Lima.
- **Usos de `toISOString().slice(...)` en el frontend** (23 en total) son anteriores a esta fase. Envían UTC o recortan el día en UTC y
  conviene revisarlos al tocar cada pantalla.
- **Mensajes de auditoría**: siguen mostrando `#<guid>`, que es largo. Se podría acortar en la pantalla.
