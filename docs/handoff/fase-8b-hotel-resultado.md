# Resultado: Fase 8b (hotel: URLs según el ADR 0002)

- **Repositorio:** `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel`
- **Rama:** `dev/claude-tenancy` (sin push)
- **Fecha:** 2026-12-08

---

## 1. Hallazgos previos al cambio (investigación inicial)

Antes de modificar código se revisó cómo resolvía el hotel cada capa del sistema:

- **Backend (`HotelSaas`, .NET 10 + EF Core + esquema por empresa `control` / `t_<id>`)**:
  - `Shared/Infrastructure/Tenancy/HotelCode.cs`: solo tenía 13 palabras reservadas (`app`, `admin`, `api`, `www`, `mail`, `demo`, `soporte`, `support`, `static`, `status`, `docs`, `blog`, `test`); faltaban varias de las 21 del ADR 0002 (`login`, `logout`, `registro`, `signup`, `dashboard`, `landing`, `public`, `assets`, `images`, `favicon`, `robots`, `sitemap`, `help`). No leía la cabecera `X-Tenant`.
  - `Shared/Infrastructure/Tenancy/TenancyOptions.cs`: `HotelUrlPattern` asumía subdominios por hotel (`https://hotel-{code}.gaedet.com`), y si estaba vacío devolvía `App:BaseUrl` sin `/{code}`.
  - `Shared/Middlewares/TenantResolutionMiddleware.cs`: fijaba `ITenantContext` desde el claim `tenant_id` y validaba `tenant_schema`, pero no leía `X-Tenant` ni rechazaba con **403 `tenant_mismatch`** cuando la cabecera contradecía el JWT.
  - `Modules/Auth/Infrastructure/Services/AuthService.cs`:
    - El JWT emitía `tenant_id`, `tenant_schema` y `tenant_code` (sin el claim `tenant` del ADR 0002).
    - `LoginAsync`, `ForgotPasswordAsync`, `ResetPasswordAsync` y `RedeemHandoffAsync` tomaban `subdomain` únicamente del cuerpo JSON, no de `X-Tenant`.
    - El login ya devolvía 401 genérico (`"Correo o contraseña incorrectos. Verifica tus datos e intenta de nuevo."`) y ya aplicaba `LoginThrottle` (5 fallos por `hotel|correo` y 30 por IP en 15 min), incluso cuando el hotel o usuario no existe.
    - `RefreshTokenAsync` no validaba `X-Tenant` contra la empresa del usuario.
    - `TenantProvisioner.ProvisionAsync` rechazaba `demo` siempre (no existía seed interno para la empresa `demo`).
  - `Program.cs`: CORS tenía hardcodeados los hosts de segundo nivel (`https://app.hotel.gaedet.com`, `https://admin.hotel.gaedet.com`) y no descartaba comodines `*` en `Cors:Origins`.
- **`frontend` (app principal, Next.js 15)**:
  - `shared/lib/tenantHost.ts` resolvía la empresa por hostname (`hotel-{code}.gaedet.com`, `hotel-app.gaedet.com` como puerta `/entrar`, `{code}.localhost`, `localhost` en modo single).
  - Todas las rutas vivían directamente en la raíz (`app/(auth)/`, `app/(dashboard)/`, `app/impersonate/`, `app/onboarding/`, `app/activate-plan/`, `app/logout/`), no bajo `app/[hotel]/`.
  - `middleware.ts` redirigía según `Host` entre puerta y subdominio de hotel.
  - `modules/auth/store.ts` y `lib/api.ts` guardaban tokens en `sessionStorage` (`access_token`) / `localStorage` (`refresh_token`, `gaedet-auth`) y cookies marcadoras (`gaedet_session`, `gaedet_hotel`) en `Path=/` con `Domain=NEXT_PUBLIC_COOKIE_DOMAIN`, sin aislar cookies por ruta de hotel ni enviar `X-Tenant`.
  - `app/(auth)/login/page.tsx` y `entrar/page.tsx` consultaban `GET /api/v1/auth/hotels/{code}` revelando si el hotel existía o no.
  - No existía experiencia de `/demo` en `frontend`.
- **`frontend-admin` (superadmin, Next.js 15)**:
  - Ya llamaba a `/api/v1/...` en el mismo origen, pero `next.config.mjs` reescribía todo `/api/:path*` sin acotar a superadmin/auth.
  - `companies/[id]/page.tsx` mantenía su propia lista reducida de 13 códigos reservados y abría `res.redirectUrl` del backend para impersonación.
- **`frontend-public` (sitio comercial SSG, Next.js 15)**:
  - `src/lib/site.ts` apuntaba por defecto a `https://app.hotel.gaedet.com` y `PUBLIC_API_URL=http://localhost:8080` (y `docker-compose.yml` le pasaba `https://api.hotel.gaedet.com`).
  - `/demo` redirigía a `/contacto?asunto=demo` mientras no existiera `demo.hotel.gaedet.com`.
  - `Header.tsx` leía `gaedet_session=1` suponiendo cookie compartida con `Domain=.hotel.gaedet.com` y enlazaba a `APP_URL/login`, `APP_URL/dashboard` y `APP_URL/logout`.
- **Despliegue (`nginx/`, `deploy/`, `docker-compose.yml`, `.env.example`)**:
  - `nginx/nginx.conf`: un único `server { listen 80; }` hacia `frontend` y `backend` sin separar los tres hosts ni filtrar `/api/*`.
  - `deploy/nginx.gaedet.conf.example`: usaba `app.hotel.gaedet.com` y `admin.hotel.gaedet.com`, exponía todo `/api/` en `hotel.gaedet.com` y no proxificaba `/api/` en admin.
  - `deploy/vps/gaedet-hotel.caddy`: ya usaba los tres hosts de un nivel (`hotel-app`, `hotel-admin`, `hotel`), pero no bloqueaba `/api/v1/admin*` en `hotel-app`, no filtraba `/api/*` en `hotel.gaedet.com`, no proxificaba `/api/*` en `hotel-admin` y no tenía 301 desde hosts heredados de un nivel.
  - `docker-compose.yml`: pasaba `NEXT_PUBLIC_API_URL="/api"` a `frontend` (que se concatenaba con `/api/v1`) y `NEXT_PUBLIC_APP_URL=https://app.hotel.gaedet.com` + `NEXT_PUBLIC_API_URL=https://api.hotel.gaedet.com` a `frontend-public`.

---

## 2. Cambios realizados por bloque

### Backend (`d1d3b8e`)
- `backend/src/HotelSaas/Shared/Infrastructure/Tenancy/HotelCode.cs`: constantes `HeaderName = "X-Tenant"` y `DemoCode = "demo"`, helper `FromHeader(HttpRequest?)`, lista `Reserved` ampliada a los 21 nombres del ADR 0002 (+ códigos internos `mail`, `support`, `docs`, `blog`, `test`, `register`), y sobrecarga `Check(string?, bool allowDemo)` para permitir `demo` únicamente al seed interno.
- `backend/src/HotelSaas/Shared/Infrastructure/Tenancy/TenancyOptions.cs`: `HotelUrl(code, fallbackBase)` genera URLs por ruta (`https://hotel-app.gaedet.com/{code}` o `{App:BaseUrl}/{code}` cuando no hay patrón).
- `backend/src/HotelSaas/Shared/Infrastructure/Tenancy/TenantProvisioner.cs`: parámetro opcional `allowDemo = false` para que solo `DemoSeeder` pueda provisionar `demo`.
- `backend/src/HotelSaas/Shared/Middlewares/TenantResolutionMiddleware.cs`: con sesión manda el JWT; si llega `X-Tenant` y no coincide con la empresa del token (`tenant` / `tenant_code` / `info.Code`), responde **403** con `ApiResponse<object>.Fail("tenant_mismatch", ...)` (incluso en tokens de impersonación) sin fijar contexto ni ejecutar la ruta.
- `backend/src/HotelSaas/Modules/Auth/Infrastructure/Services/AuthService.cs`:
  - JWT emite claim `tenant` (ADR 0002) junto a `tenant_code`, `tenant_id` y `tenant_schema`.
  - `LoginAsync`, `RedeemHandoffAsync`, `ForgotPasswordAsync` y `ResetPasswordAsync` leen `X-Tenant` (con respaldo de `subdomain` en body; si ambos vienen y difieren, el login devuelve el mismo 401 genérico y cuenta en `LoginThrottle`).
  - `RefreshTokenAsync` valida `X-Tenant` contra el hotel del refresh token y responde **403 `tenant_mismatch`** ante discrepancia.
  - `LoginAsync` y `RefreshTokenAsync` devuelven `HotelCode` en la respuesta.
- `backend/src/HotelSaas/Modules/Auth/Endpoints/AuthEndpoints.cs`: `GET /auth/hotels/{code}` valida `HotelCode.Check(c, allowDemo: true)` antes de consultar BD.
- `backend/src/HotelSaas/Modules/Auth/Infrastructure/Seeders/DemoSeeder.cs`: seed interno idempotente (controlado por `Demo:Enabled`, por defecto `true`) que crea la empresa real `demo` («Hotel Demo Gaedet») con `allowDemo: true`, su esquema, 1 sede, 2 pisos, 3 tipos de habitación, 6 habitaciones y 3 cuentas de demostración (`admin@demo.gaedet.com`, `recepcion@demo.gaedet.com`, `limpieza@demo.gaedet.com`; clave configurable vía `Demo:Password`, por defecto `Demo1234!`).
- `backend/src/HotelSaas/Program.cs`: registra y ejecuta `DemoSeeder`; orígenes CORS actualizados a `hotel-app.gaedet.com`, `hotel-admin.gaedet.com`, `hotel.gaedet.com` y `localhost:3000..3002`, descartando cualquier entrada con comodín `*` en `Cors:Origins`.
- `backend/src/HotelSaas.Tests/TenancyUrlTests.cs`, `fixtures/hotel-code-cases.json`, `RoomTypeCatalogInventoryTests.cs`: 45 casos xUnit nuevos (los 21 reservados del ADR 0002, `demo` solo para seed interno, `FromHeader`, middleware con `X-Tenant` coincidente/distinto/ausente/impersonación/superadmin, `HotelUrl` por ruta y límite de intentos de login).

### `frontend` — app principal (`1b9d61d`)
- `frontend/src/shared/lib/hotelCode.ts` y `frontend/src/shared/lib/tenant.ts`: resolución por primer segmento de ruta (`normalizeTenant`, `isReservedSegment`, `tenantFromPath`, `getTenant`, `withTenant`, `stripTenant`, `codeFromInput`, `hotelDisplayUrl`, `rememberedHotel`, `hotelCookie`), sincronizada con `hotel-code-cases.json`. Eliminados `tenantHost.ts` y `tenantHost.test.ts`; añadido `tenant.test.ts`.
- `frontend/src/lib/navigation.ts` y `frontend/src/lib/tenant-link.tsx`: envoltorios `useTenant`, `useRouter`, `usePathname`, `redirect` y `Link` al estilo de la veterinaria; actualizados los imports en las 87 páginas/componentes/hooks del área de trabajo, y `NewTabLink.tsx` actualizado para anteponer `/<hotel>` en enlaces internos.
- `frontend/src/modules/auth/session.ts` y `frontend/src/modules/auth/store.ts`: cookies de sesión `gaedet_at`, `gaedet_rt` y `gaedet_session` acotadas a **`Path=/<hotel>`** (`SameSite=Lax`, `Secure` en HTTPS), perfil persistido por hotel (`gaedet-auth:<hotel>`) e impersonación aislada por hotel (`gaedet_impersonating:<hotel>`), limpiando restos heredados en `Path=/`.
- `frontend/src/lib/api.ts`: adjunta cabecera `X-Tenant: <hotel>` y `Authorization: Bearer` desde la cookie del hotel actual; ante `403 tenant_mismatch` limpia la sesión y lleva a `/<hotel>/login`; refresco y redirecciones (`company_expired`, `company_suspended`) conscientes del hotel.
- `frontend/src/modules/auth/useHandoff.ts`, `modules/live/client.ts`, `shared/hooks/useLiveConnection.ts`, `shared/components/layout/ImpersonationBadge.tsx`, `modules/alerts/notifications.ts`: adaptados a `session.ts` y rutas `/<hotel>/...`.
- Rutas reorganizadas bajo `frontend/src/app/[hotel]/`:
  - `app/[hotel]/layout.tsx`: valida `normalizeTenant(hotel) === hotel` y responde **404** (`notFound()`) con cualquier nombre reservado (salvo `demo`) o mal formado.
  - `app/[hotel]/page.tsx`: en `/demo` renderiza `DemoAccessCard` (acceso rápido como Administrador, Recepcionista o Housekeeping); en otros hoteles redirige a `/<hotel>/dashboard` (con cookie) o `/<hotel>/login` (sin cookie).
  - `app/[hotel]/(auth)/login/page.tsx`: toma el hotel de la URL (sin campo de empresa y sin consultar existencia del hotel antes de enviar); en `/demo/login` ofrece además los 3 botones de acceso rápido.
  - `app/[hotel]/(dashboard)/...`, `impersonate/`, `onboarding/`, `activate-plan/`, `logout/`, `forgot-password/`, `reset-password/`: todas dentro de `[hotel]`, con `DemoBanner` en el layout cuando `hotel === 'demo'`.
  - `app/page.tsx`: raíz `/` con «Código de tu hotel» (propone el último recordado y navega a `/<hotel>/login` o `/demo`, con enlaces a `/register` y `/demo`). `app/entrar/page.tsx` redirige a `/`.
  - `app/(gateway)/register/page.tsx`: registro en `/register`, muestra vista previa `hotel-app.gaedet.com/<código>` y tras crear navega a `/<hotel>/onboarding#c=<handoff>`.
- `frontend/src/middleware.ts`: protege `/<hotel>/<ruta>` exigiendo cookie de sesión de ese hotel (`307` → `/<hotel>/login`), dejando pasar `/`, `/register`, `/entrar`, los reservados (para 404 en `[hotel]/layout.tsx`) y las rutas públicas dentro del hotel (`login`, `forgot-password`, `reset-password`, `impersonate`, `onboarding`, `logout`).

### `frontend-admin` y `frontend-public` (`51fecaa`)
- `frontend-admin/next.config.mjs`: acota el rewrite same-origin `/api` únicamente a `/api/v1/admin/:path*`, `/api/v1/auth/login`, `/api/v1/auth/refresh` y `/api/v1/auth/logout`.
- `frontend-admin/src/app/(dashboard)/companies/[id]/page.tsx`: lista `RESERVED` alineada con ADR 0002; enlaces del hotel e impersonación resueltos hacia `NEXT_PUBLIC_APP_URL/<hotel>/...` (configurable por entorno).
- `frontend-public/src/lib/site.ts`, `lib/plans.ts`, `next.config.mjs`, `components/Header.tsx`, `app/precios/page.tsx`, `Dockerfile`:
  - `APP_URL` por defecto `https://hotel-app.gaedet.com`, `PUBLIC_API_URL` vacío por defecto (mismo origen `/api/v1/...`), `DEMO` apunta por defecto a `${APP_URL}/demo` (configurable vía `NEXT_PUBLIC_DEMO_URL`), `loginHref` apunta a `${APP_URL}` (selector en `/`), `registerHref` a `${APP_URL}/register`.
  - `next.config.mjs` añade rewrites same-origin limitados a `/api/v1/plans*` y `/api/v1/contact`, y redirects `/login`, `/register`, `/demo` hacia las URLs nuevas.
  - Eliminada la lectura cross-domain de `gaedet_session` (`NEXT_PUBLIC_COOKIE_DOMAIN`) en `Header.tsx` y `Dockerfile`.

### Despliegue — solo archivos, sin desplegar (`4610537`)
- `nginx/nginx.conf`: tres bloques `server` fijos de un nivel (`hotel-app.gaedet.com`/`localhost`, `hotel-admin.gaedet.com`, `hotel.gaedet.com`), sin comodines, con filtro de `/api/*` según la tabla del ADR 0002 y WebSockets SignalR en `hotel-app` con `access_log off`.
- `deploy/nginx.gaedet.conf.example`: actualizado a los tres hosts fijos de un nivel con filtrado estricto de `/api/*` por host y bloques 301 individuales para hosts heredados de un nivel (`hotel-sol.gaedet.com`, `hotel-friendly-aqp.gaedet.com`).
- `deploy/vps/gaedet-hotel.caddy`: filtrado estricto de `/api/*` en los tres hosts fijos y bloques 301 individuales para hosts heredados de un nivel.
- `docker-compose.yml`, `deploy/vps/docker-compose.yml`, `deploy/vps/deploy.sh`, `frontend/Dockerfile`, `.env.example`: actualizados con las variables nuevas (`SITE_URL`, `APP_URL`, `ADMIN_URL`, `DEMO_URL`, `DEMO_ENABLED`, `HOTEL_URL_PATTERN`, `PUBLIC_API_URL=""`, `NEXT_PUBLIC_API_URL=""` en Docker) y CORS exacto sin comodines.

### Documentación y ADR (`8ad03c5`)
- Copiado tal cual el ADR en `docs/adr/0002-urls-por-producto-y-empresa.md` (`diff -q` sin diferencias).
- Actualizados `README.md`, `docs/despliegue.md`, `docs/adr/026-multitenancy-esquema-por-empresa.md`, `CLAUDE.md`, `specs/hotel_saas_consolidado.md` y `specs/modulo_14_superadmin.md`.

---

## 3. Commits en `dev/claude-tenancy` (sin push)

1. `d1d3b8e` — `feat(backend): empresa por cabecera X-Tenant, reservados del ADR 0002 y seed de demo`
2. `1b9d61d` — `feat(frontend): hotel como primer segmento de ruta, cookies Path=/<hotel>, envoltorios y /demo`
3. `51fecaa` — `feat(frontends): /api en mismo origen y URLs nuevas en frontend-admin y frontend-public`
4. `4610537` — `chore(deploy): nginx/caddy con tres hosts fijos sin comodines, filtro /api, 301 y variables ADR 0002`
5. `8ad03c5` — `docs: copiar ADR 0002 y actualizar documentación y specs a URLs por ruta`

---

## 4. Verificación y pruebas

### Backend (Docker `mcr.microsoft.com/dotnet/sdk:10.0`)
- `dotnet build HotelSaas.sln` → **OK** (0 errores).
- `dotnet test src/HotelSaas.Tests/HotelSaas.Tests.csproj` → **OK**: **713 passed, 0 failed, 0 skipped** (668 existentes + 45 nuevos de `TenancyUrlTests` y tabla compartida `hotel-code-cases.json`).

### Frontends
- **`frontend`**:
  - `npm run lint` → **0 errores** (1 warning preexistente en archivo no tocado: `src/app/[hotel]/(dashboard)/invoicing/[id]/print/page.tsx:92:20` `@next/next/no-img-element`).
  - `npx tsc --noEmit` → **OK**.
  - `npm run build` (Next.js 15.5.14) → **OK** (todas las rutas bajo `/[hotel]/...`, `/`, `/register`, `/entrar`).
  - Pruebas unitarias `src/shared/lib/tenant.test.ts` (`node --test`, incluyendo tabla compartida `hotel-code-cases.json`) → **7 passed, 0 failed**.
- **`frontend-admin`**:
  - `npx tsc --noEmit` → **OK**.
  - `npm run build` → **OK** (14/14 páginas generadas).
  - `npm run lint`: preexistente — el proyecto no tiene `.eslintrc.json` (solo `eslint` + `eslint-config-next` en `devDependencies`), por lo que `next lint` solicita configuración interactiva; no se agregó configuración nueva ajena al encargo.
- **`frontend-public`**:
  - `npx tsc --noEmit` → **OK**.
  - `npm run build` → **OK** (12/12 páginas generadas).
  - `npm run lint`: misma condición preexistente sin `.eslintrc.json`.

### Validación de configuración de despliegue (sin desplegar)
- `docker compose config -q` → **OK**.
- `docker compose -f deploy/vps/docker-compose.yml config -q` → **OK**.
- `bash -n deploy/vps/deploy.sh` → **OK**.

### Comprobación en local con `curl` (entorno temporal aislado: PostgreSQL 16 + backend + 3 frontends + `nginx/nginx.conf` en `:18088`)
Todos los contenedores temporales (`hotel-e2e-*`) y su red temporal fueron eliminados al terminar, sin tocar los contenedores preexistentes del entorno. Dueño restaurado a `1000:1000` en `backend/`, `frontend/`, `frontend-admin/` y `frontend-public/`.

- `GET /` (`Host: hotel-app.gaedet.com`) → **200** (selector «Código de tu hotel»).
- `GET /{admin,login,logout,dashboard,soporte,static,robots,registro,signup}` (`Host: hotel-app.gaedet.com`) → **404**.
- `GET /demo` (`Host: hotel-app.gaedet.com`) → **200** (pantalla de acceso rápido «Hotel Demo Gaedet»).
- `GET /demo/dashboard` sin cookie → **307** hacia `/demo/login`.
- `POST /api/v1/auth/login` con `X-Tenant: demo` (`admin@demo.gaedet.com`) → **200**, JWT con claim `"tenant": "demo"`.
- `GET /api/v1/branches` con Bearer `demo` + `X-Tenant: demo` → **200**.
- `POST /api/v1/auth/register` con `hotelCode` ∈ `{demo, admin, login}` → **422** rechazado.
- `POST /api/v1/auth/register` con `hotelCode: "hotel-sol"` → **201**, `redirectUrl: "https://hotel-app.gaedet.com/hotel-sol/onboarding#c=..."`.
- `POST /api/v1/auth/login` con `X-Tenant: hotel-sol` → **200**; con `X-Tenant: hotel-fantasma` → **401** con mensaje genérico (`Correo o contraseña incorrectos...`).
- `GET /api/v1/branches` con Bearer `hotel-sol` + `X-Tenant: demo` → **403** `{"data":null,"message":null,"errors":[{"field":"tenant_mismatch","message":"Tu sesión corresponde a otro hotel. Vuelve a iniciar sesión."}]}`.
- `GET /api/v1/admin/dashboard` en `Host: hotel-app.gaedet.com` y `Host: hotel.gaedet.com` → **404** (bloqueado por nginx).
- `POST /api/v1/auth/login` (`panel: "admin"`) + `GET /api/v1/admin/dashboard` en `Host: hotel-admin.gaedet.com` → **200**; `GET /api/v1/branches` en `Host: hotel-admin.gaedet.com` → **404**.
- `POST /api/v1/admin/companies/{id}/impersonate` en `Host: hotel-admin.gaedet.com` → **200**, `redirectUrl: "https://hotel-app.gaedet.com/hotel-sol/impersonate#c=..."`.
- `GET /` y `GET /api/v1/plans` en `Host: hotel.gaedet.com` → **200**; `GET /api/v1/branches` → **404**; `GET /demo` → **307** a `https://hotel-app.gaedet.com/demo`.

---

## 5. Redirecciones 301 mantenidas y hosts que no se pueden mantener

- **Sí mantenidas (bloques fijos de un solo nivel cubiertos por el certificado gratuito `*.gaedet.com`, sin comodines)** en `deploy/nginx.gaedet.conf.example` y `deploy/vps/gaedet-hotel.caddy`:
  - `https://hotel-sol.gaedet.com/*` → `301 https://hotel-app.gaedet.com/hotel-sol$request_uri`
  - `https://hotel-friendly-aqp.gaedet.com/*` → `301 https://hotel-app.gaedet.com/friendly-aqp$request_uri`
  - Cualquier otro subdominio de primer nivel `hotel-<slug>.gaedet.com` que haya estado publicado se añade como bloque fijo individual equivalente (nunca con comodín).
- **No se pueden mantener por HTTPS bajo Cloudflare gratuito**:
  - Hosts de segundo nivel **`app.hotel.gaedet.com`**, **`admin.hotel.gaedet.com`**, **`api.hotel.gaedet.com`** y **`demo.hotel.gaedet.com`**: el certificado universal gratuito de Cloudflare (`*.gaedet.com`) solo cubre un nivel, por lo que no tienen certificado en el borde (se requeriría Advanced Certificate Manager de pago o nube gris sin protección Cloudflare). Sus registros DNS antiguos deben retirarse tras migrar.

---

## 6. Pendientes

1. **DNS en Cloudflare (al desplegar)**: asegurar registros fijos en nube naranja para `hotel.gaedet.com`, `hotel-app.gaedet.com` y `hotel-admin.gaedet.com` (más los hosts de primer nivel legados mientras duren sus 301) y retirar los registros de segundo nivel (`app.hotel`, `admin.hotel`, `api.hotel`, `demo.hotel`) y cualquier comodín.
2. **Despliegue**: ejecutar `deploy/vps/deploy.sh` en la ventana correspondiente (no ejecutado en esta sesión según indicación).
3. **Sondas Python (`backend/tools/tenant_auth_probe.py`)**: si se siguen ejecutando contra entornos con `X-Tenant` o URLs por ruta, verificar si alguna aserción espera aún `hotel-{code}.gaedet.com` (el backend mantiene compatibilidad con `subdomain` en body como respaldo).
4. **Demo interactiva ampliada**: `DemoSeeder` crea la empresa `demo` con sede, pisos, tipos, habitaciones y 3 roles listos para operar; queda pendiente si se desea añadir datos ficticios adicionales (reservas/huéspedes/caja de ejemplo) y tarea programada de reseteo cada 24 horas según spec §0.7.1.
5. **ESLint en `frontend-admin` y `frontend-public`**: añadir `.eslintrc.json` en una tarea aparte si se desea correr `npm run lint` de forma no interactiva en CI.
