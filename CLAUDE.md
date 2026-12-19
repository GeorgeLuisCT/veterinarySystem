# CLAUDE.md

Sistema de gestión para clínicas veterinarias (agenda, historia clínica, laboratorio, cirugía, hospitalización, grooming, ventas, caja,
inventario, trabajo de campo), SaaS multi-tenant. Peruano: soles, IGV, RUC.

## Estructura

- `backend/` — API .NET 10 (`src/VetSaas`) y pruebas (`src/VetSaas.Tests`).
- `veterinarysystemfront/` — app de las clínicas (Next.js 15, puerto 3100 en local): `/<clínica>/login`, `/<clínica>/dashboard`.
- `vet-admin/` — panel del superadministrador (Next.js, 3102).
- `vet-public/` — web comercial y registro de clínicas (Next.js, 3101).
- `docs/` — ADR (`docs/adr/`), `autenticacion.md`, `correo.md`, `catalogos.md`, `preferencias.md`; `docs/handoff/` resultados por fase.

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
- Frontends: `npm run lint` y `npm run build` en cada carpeta. En local la app usa `NEXT_PUBLIC_API_URL`/`INTERNAL_API_URL` hacia el
  backend (8085 en desarrollo).
- Todo junto: `docker compose up -d --build` (ver `README.md` para las variables).

## Convenciones

- C#: PascalCase, interfaces con `I`, servicios por módulo en `Modules/<Módulo>/{Application,Domain,Endpoints,Infrastructure}`.
- DB: `snake_case`; tablas nuevas con UUID v7 (`Guid.CreateVersion7()`) y `timestamptz` en UTC. Las tablas antiguas usan ids `long`
  (pasar a UUID es una fase posterior del ADR 0003 §8).
- Textos para el usuario en español; código e identificadores en inglés.
- Commits: Conventional Commits en español.

## Rama actual

`feat/dotnet-backend` (migración del backend a .NET y estandarización del ADR 0003). No hacer push sin pedirlo.
