# CLAUDE.md

Sistema de gestión para clínicas veterinarias (agenda, historia clínica, laboratorio, cirugía, hospitalización, grooming, ventas, caja,
inventario, trabajo de campo), SaaS multi-tenant. Peruano: soles, IGV, RUC.

## Estructura

- `backend/` — API .NET 10 (`src/VetSaas`) y pruebas (`src/VetSaas.Tests`).
- `veterinarysystemfront/` — app de las clínicas (Next.js 15.5 + React 19, puerto 3100 en local): `/<clínica>/login`, `/<clínica>/dashboard`.
- `vet-admin/` — panel del superadministrador (Next.js, 3102).
- `vet-public/` — web comercial y registro de clínicas (Next.js, 3101).
- `docs/` — ADR (`docs/adr/`), `autenticacion.md`, `autorizacion.md`, `trazabilidad.md`, `zona-horaria.md`, `correo.md`, `catalogos.md`,
  `preferencias.md`; `docs/handoff/` resultados por fase.

## Reglas de arquitectura (leer antes de tocar lo transversal)

- **ADR 0001**: un schema de PostgreSQL por clínica (`t_<slug>`); plataforma en el schema `platform`. Sin columnas de empresa en las
  tablas de negocio.
- **ADR 0002**: la clínica sale de la URL (`vet-app.gaedet.com/<clínica>/...`) y viaja en `X-Tenant`; con sesión manda el JWT y si no
  coinciden responde `403 TENANT_MISMATCH`. Hosts: `vet-app`, `vet-admin`, `vet`.
- **ADR 0003** (estándar común con la ferretería y el hotel): login con correo, access JWT de 15 min y refresh rotativo de 30 días,
  recuperación de contraseña por correo, 2FA obligatorio del superadmin, tokens solo en cookies HttpOnly vía BFF de Next, cuerpo de error
  único `{code, message, errors, traceId}` con códigos `UPPER_SNAKE_CASE` del catálogo `ErrorCodes`. Detalle: `docs/autenticacion.md`
  y `docs/correo.md`.
- Contraseñas solo por `IPasswordHasher` (BCrypt 12 sobre SHA-256, prefijo `$bcrypt-sha256$`). Correos siempre con `Emails.Normalize`.
- Un correo se manda **encolando** con `IEmailSender` en la misma transacción, nunca enviando directo.
- Errores: lanzar las excepciones de `Shared/Application/Exceptions.cs`; no armar cuerpos de error a mano en los endpoints.
- En el frontend, las llamadas pasan por `services/api.tsx` (proxy `/<clínica>/api/proxy`); nunca leer ni guardar tokens en JS.
- **Endpoint nuevo → clasificarlo en `EndpointAccessMap`** (público, plataforma, autenticado o permiso `modulo.accion` de
  `Permissions`). La API no arranca si falta una ruta, sobra una o usa un permiso inexistente; si el módulo es vendible, también en
  `FeatureGateMap`. Nada de `RequireRoles` ni de comparar nombres de rol: en el frontend se muestra por permiso (`config/permissions.ts`).
  Ver `docs/autorizacion.md`.
- **Toda sucursal pedida pasa por el servicio de alcance** (`IBranchScope`: `FilterAsync`/`ReferenceAsync`/`RequireAsync`/
  `EnsureAsync`; filtrar con `InBranches`). Una sucursal ajena responde 403 `FORBIDDEN`; «Todas» solo con más de una sucursal y
  `settings.branch`/`branches.manage`, y devuelve solo las del usuario; el administrador (`branches.manage`) abarca toda la clínica.
  La API no arranca si un endpoint recibe una sucursal sin pedir `IBranchScope` (`BranchScopeGuard`). Ver `docs/autorizacion.md`.
- **Un registro por id (o referenciado en el cuerpo) de otra sede responde 404**, igual que si no existiera: lo aplica solo
  `BranchRecordFilter` con el mapa `BranchRecords`. **Id nuevo en una ruta, en `?id=` o como `…Id` de un cuerpo → clasificarlo en
  `BranchRecords`** (registro de una sucursal o de toda la clínica, con motivo); si no, la API no arranca (`BranchRecordGuard`).
  Traslados: origen del usuario, destino cualquier sede de la clínica. Un empleado es de las sedes donde está **activo**: activarlo o
  restaurarlo exige que ya sea de una sede del usuario (o `branches.manage`), y las listas de personal y usuarios solo muestran a esos.
- **Operación que mueva dinero, cambie accesos (usuarios, roles, contraseñas, correo de acceso) o datos de clientes/pacientes →
  evento de auditoría** con `IAuditLog.Stage` antes del `SaveChanges` (misma transacción), código del catálogo `AuditEvents`.
  `audit_logs` es solo de anexado (trigger). Ver `docs/trazabilidad.md`.
- **«Hoy»/«ahora» de una clínica por `IBranchClock`** (zona de la sucursal, `America/Lima` por defecto). Prohibido `DateTime.Now`,
  `DateTime.Today`, `UtcNow.Date` y `CURRENT_DATE` en lógica de negocio; `IClock` solo para la plataforma. Ver `docs/zona-horaria.md`.
- `GET /health` (vivo) y `GET /health/ready` (base en ≤ 2 s; si no, 503 `SERVICE_UNAVAILABLE`), públicos.

## Compilar, probar y correr

El SDK de .NET corre en Docker (`backend/build.sh`):

```bash
cd backend
./build.sh build src/VetSaas/VetSaas.csproj
./build.sh test                       # xUnit + Testcontainers (PostgreSQL real; prohibido InMemory/SQLite)
```

- Migraciones EF Core por contexto (`PlatformDbContext`, `TenantDbContext`), en `Shared/Infrastructure/Persistence/Migrations/`. Se
  aplican al arrancar a `platform` y a cada schema de clínica. Generarlas con `./build.sh "tool run dotnet-ef migrations add <Nombre> ..."`.
- Base local de desarrollo: contenedor `vet_pg_dev` (puerto 5544, `vet/vet`, base `vet_dev`); `appsettings.Development.json` apunta ahí.
  Con la base vacía, al arrancar se crean el superadmin `super@vet.local` / `superadmin-dev-1234` (pide 2FA la primera vez) y la clínica
  `coryvet` con su admin `admin@coryvet.local` / `coryvet-dev-1234` (`Tenancy:BootstrapTenant`).
- Frontends (Next 15.5, React 19, ESLint 9 con `eslint.config.mjs`): `npm run lint` (= `eslint .`) y `npm run build` en cada carpeta; la app de las clínicas además `npm test` (vitest, `src/**/*.test.ts`). En local la app usa `NEXT_PUBLIC_API_URL`/`INTERNAL_API_URL` hacia el
  backend (8085 en desarrollo).
- Todo junto: `docker compose up -d --build` (ver `README.md` para las variables). Nginx no expone `/api/auth/*` ni
  `/api/platform/*` al navegador: solo el BFF de Next los llama por la red interna.
- CI (`.github/workflows/ci.yml`): build + test del backend con PostgreSQL real y `npm ci`/lint/build de los tres frontends.

## Convenciones

- C#: PascalCase, interfaces con `I`, servicios por módulo en `Modules/<Módulo>/{Application,Domain,Endpoints,Infrastructure}`.
- **Ids: UUID v7 en todas las tablas** (PK y FK `uuid`, ADR 0003 §8). Se generan en la app con `Ids.New()` (monótono: ordenar por id
  = orden de creación); EF los asigna solo a toda PK `Guid` (`UuidV7Keys`) y un `INSERT` a mano debe pasar el id. Rutas con
  `{id:guid}`; un id mal formado responde 400 `BAD_INPUT` con el campo, uno inexistente 404. «Sin id» es `null` (`Ids.Has`), nunca
  `0`; «Todas las sucursales» es `Guid.Empty`. En el frontend los ids son `string` (`lib/ids.ts`): prohibido `Number(id)`/`parseInt`.
- **«Hoy»/«ahora» en el frontend: solo `src/lib/dates.ts`** (zona de la sucursal). Prohibido `new Date().toISOString().slice(...)` y `new Date()` como «hoy»; ver `docs/zona-horaria.md`.
- **«Todas las sucursales»**: el selector la ofrece solo con más de una sucursal y en las rutas de `config/consolidated-views.ts` (listados cuyo backend acepta «sin sucursal»); en otras pantallas la sucursal es obligatoria. El backend lo exige igual (`IBranchScope`): sin el permiso o con una sola sucursal, 403.
- **Instantes en `timestamptz` UTC** y fechas de calendario en `date` (ADR 0003 §5). La API responde los instantes con `Z`; un valor
  recibido sin zona se toma como hora de pared de la sucursal de la sesión. Filtros por día con `IBranchClock.DayStartUtc`, SQL de
  reportes que agrupa por día con `ReportSql.Day(...)`. Ver `docs/zona-horaria.md`.
- DB: `snake_case`; migraciones EF desde cero (una inicial por contexto, diciembre 2026).
- Textos para el usuario en español; código e identificadores en inglés.
- Commits: Conventional Commits en español.

## Rama actual

`feat/dotnet-backend` (migración del backend a .NET y estandarización del ADR 0003). No hacer push sin pedirlo.
