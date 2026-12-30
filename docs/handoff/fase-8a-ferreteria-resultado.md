# Resultado: Fase 8a (ferretería: URLs según el ADR 0002)

- **Repositorio:** `/home/george/Desktop/SoftwareProyects/GaedetHardwareStore/gaedet-hardware-store`
- **Rama:** `feat/dotnet-migration` (sin push)
- **Fecha:** 2026-12-08

---

## 1. Hallazgos previos al cambio (investigación inicial)

Antes de modificar código se revisó cómo resolvía la empresa cada pieza del sistema:

- **Backend (`Ferreteria.Api`)**:
  - `Shared/Tenancy/Tenancy.cs`: `RequestContext`, `TenantSchemaRegistry` (caché 5 s consultando `SELECT count(*) FROM control.company WHERE schema_name = @schema AND status = 'ACTIVE' AND deleted_at IS NULL`) y `TenantConnectionInterceptor`. No existía lectura de cabecera `X-Tenant` ni lista de nombres reservados.
  - `Shared/Security/AuthenticationMiddleware.cs` y `Jwt.cs`: el JWT llevaba `sub`, `type`, `company_id`, `tenant_schema`, `roles` y `branches` (no llevaba claim `tenant` con el slug/subdominio), y no se validaba `X-Tenant` contra el token.
  - `Modules/Security/SecurityModule.cs`: `POST /auth/login` exigía `subdomain` obligatorio en el body (`[NotBlank]`); devolvía 401 `INVALID_CREDENTIALS` genérico si no existía la empresa, el usuario o fallaba la contraseña.
  - `Modules/PlatformAdmin/`: `POST /auth/support-exchange` exigía `subdomain` obligatorio en el body.
  - `Modules/Provisioning/ProvisioningModule.cs`: `POST /admin/companies`, `POST /platform-admin/companies`, `POST /signup` y `GET /features/catalog` no rechazaban nombres reservados del ADR 0002 y las rutas públicas vivían fuera de `/api/public/*`.
  - `Modules/Storefront/StorefrontModule.cs`: `StorefrontTenantMiddleware` y `StorefrontEndpoints` solo atendían `/store/{slug}...` (sin prefijo `/api/store/{slug}` ni validación de `X-Tenant`).
  - `Program.cs`: CORS usaba `CORS_ALLOWED_ORIGIN_PATTERNS` con regex de comodines (`http://*.localhost:3000`, etc.) y no permitía `X-Tenant` en `WithHeaders`.
- **`frontend` (app principal)**:
  - `lib/auth/subdomain.ts` (y `subdomain.test.ts`): resolvía la empresa desde `Host`/`window.location.hostname` (`<subdominio>.dominio.tld` o `<subdominio>.localhost`, cayendo a `NEXT_PUBLIC_DEFAULT_SUBDOMAIN` en `localhost` plano).
  - `app/api/auth/login/route.ts` y `support-exchange/route.ts`: llamaban `resolveSubdomainFromHost(request.headers.get("host"))` y seteaban cookies `ferreteria_at` y `ferreteria_rt` con `path: "/"`.
  - `app/api/proxy/[...path]/route.ts`: reenviaba `Authorization: Bearer` sin `X-Tenant` y sin bloquear rutas de `platform-admin`/`admin`.
  - `lib/auth/cookieStorage.ts` y `lib/stores/auth.ts`: persistían `ferreteria_auth` con `path=/`.
  - `proxy.ts`: protegía rutas exigiendo `ferreteria_rt`, dejando públicas `/login` y `/support/enter`.
  - `app/(auth)/login/page.tsx`: ya no tenía campo de empresa en el formulario.
  - `app/(app)/pickup-orders/page.tsx`: construía la URL de la tienda como `<subdominio>.NEXT_PUBLIC_STOREFRONT_BASE_DOMAIN`.
- **`storefront-frontend`**:
  - Ya tenía rutas en `app/[slug]/...`, pero `proxy.ts` reescribía `<slug>.NEXT_PUBLIC_STORE_BASE_DOMAIN` → `/[slug]/...`, no rechazaba nombres reservados con 404 y `lib/api.ts` llamaba cross-origin a `NEXT_PUBLIC_API_ROOT/store/<slug>...` (en prod `https://ferreteria-api.gaedet.com`).
- **`admin-frontend`**:
  - Ya usaba BFF same-origin (`/api/auth/*`, `/api/proxy/*`), pero su proxy no restringía el prefijo a `platform-admin` y `supportUrl()` armaba `NEXT_PUBLIC_TENANT_APP_URL_TEMPLATE` (`https://{subdomain}.gaedet.com/support/enter`).
- **`marketing-frontend`**:
  - `lib/api.ts` llamaba cross-origin a `NEXT_PUBLIC_API_ROOT` (`https://ferreteria-api.gaedet.com/features/catalog` y `/signup`) y `buildAppLoginUrl()` armaba `https://<subdominio>.gaedet.com/login`.
- **`deploy/`**:
  - `Caddyfile`: definía `ferreteria-api`, `ferreteria-admin`, `ferreteria-web`, `ferreteria-tienda` y un comodín `https://*.{$DOMAIN}` apuntando a `:3000` (acaparando todo el dominio).
  - `docker-compose.prod.yml` y `deploy.sh`: inyectaban `ferreteria-api`, `CORS_ALLOWED_ORIGIN_PATTERNS` con `ferreteria-web` y plantillas `{subdomain}.${DOMAIN}`.

---

## 2. Cambios realizados por bloque

### Backend (`6c325bc`)
- `Shared/Tenancy/Tenancy.cs`: se agregó `TenantSlug` (`Header = "X-Tenant"`, `ReservedSlugs` con los 21 nombres del ADR 0002 incluyendo `demo`, `IsReserved`, `FromHeader`). `TenantSchemaRegistry` ahora cachea `(Valid, Subdomain)` para el schema activo.
- `Shared/Security/Jwt.cs`: claim `tenant` en JWT de acceso y de soporte; `TenantPrincipal` incluye `Tenant`.
- `Shared/Security/AuthenticationMiddleware.cs`: con sesión manda el JWT; si llega `X-Tenant` y no coincide con la empresa del token responde **403 `TENANT_MISMATCH`**. Se añadieron `/api/public/` y `/api/store/` a los prefijos públicos.
- `Modules/Security/SecurityModule.cs`: `POST /auth/login` acepta `X-Tenant` (y mantiene respaldo con `subdomain` en body para compatibilidad). Mensaje y código genéricos (`401 INVALID_CREDENTIALS` `"Credenciales inválidas"`) si no existe la empresa, el usuario o falla la clave.
- `Modules/PlatformAdmin/PlatformAdminDomain.cs`, `PlatformAdminEndpoints.cs`, `PlatformAdminServices.cs`: `POST /auth/support-exchange` acepta `X-Tenant` (con respaldo de `subdomain` en body) y emite token de soporte con claim `tenant`.
- `Modules/Provisioning/ProvisioningModule.cs`: rechaza nombres reservados (`TenantSlug.IsReserved`, incluido `demo`) con `400 RESERVED_SUBDOMAIN` tanto en provisión admin como en alta pública. Expone además `/api/public/signup` y `/api/public/features/catalog`.
- `Modules/Storefront/StorefrontModule.cs`: `StorefrontTenantMiddleware` y `StorefrontEndpoints` atienden tanto `/api/store/{slug}` como `/store/{slug}`, rechazan nombres reservados con 404 y devuelven `403 TENANT_MISMATCH` si `X-Tenant` contradice `{slug}`.
- `Program.cs`: CORS sin comodines (`CORS_ALLOWED_ORIGINS` exacto, ignorando entradas con `*`), incluyendo `X-Tenant` en los headers permitidos.
- `Ferreteria.Tests/TenancyUrlTests.cs`: suite xUnit con 26 casos nuevos (login por `X-Tenant` y claim `tenant`, `X-Tenant` distinto → 403 `TENANT_MISMATCH`, login sin revelar existencia de empresa, rechazo de los 21 nombres reservados en `/admin/companies` y `demo` en `/api/public/signup`, `/api/public/features/catalog`, y `/api/store/{slug}` con mismatch).

### `frontend` — app principal (`7d6605b`)
- Rutas movidas bajo `app/[empresa]/`: `(app)`, `(auth)` (`login` y `support/enter`) y los route handlers BFF (`app/[empresa]/api/auth/*` y `app/[empresa]/api/proxy/[...path]`).
  - Ubicar el BFF bajo `/<empresa>/api/...` permite acotar realmente las cookies `httpOnly` (`ferreteria_at`, `ferreteria_rt`) a `Path=/<empresa>` para que el navegador las envíe solo dentro de esa ferretería y permita sesiones simultáneas en varias empresas sin colisión (y evita choque con `/api/*` en Caddy).
- `app/page.tsx`: selector en raíz `/` («Código de tu ferretería») que valida con `normalizeTenant` y lleva a `/<ferretería>/login`, con enlace a registro en `NEXT_PUBLIC_MARKETING_URL`.
- `app/[empresa]/layout.tsx`: valida `normalizeTenant(empresa) === empresa` y responde **404** (`notFound()`) con cualquier nombre reservado o slug mal formado.
- `lib/auth/subdomain.ts` y `lib/auth/subdomain.test.ts`: adaptados a resolución por ruta (`RESERVED_SLUGS`, `normalizeTenant`, `tenantFromPath`, `getTenant`, `withTenant`, `stripTenant`).
- `lib/navigation.ts` y `lib/tenant-link.tsx`: envoltorios `useTenant`, `useRouter`, `usePathname`, `redirect` y `Link` al estilo de la veterinaria; imports actualizados en las 39 páginas/componentes afectados + los 5 redirects server-side (`settings`, `inventory`, `sales`, `purchases`, `commissions`) + `TourRuntime` + `InvoiceDetailModal`.
- `lib/auth/session.ts` y `lib/auth/cookieStorage.ts`: cookies httpOnly y `ferreteria_auth` acotadas a `Path=/<empresa>`, limpiando también restos heredados en `Path=/`.
- `app/[empresa]/api/auth/login`, `logout`, `support-exchange` y `app/[empresa]/api/proxy/[...path]`: envían `X-Tenant: <empresa>`, bloquean `platform-admin`/`admin` (404), y limpian cookies ante `403 TENANT_MISMATCH`.
- `lib/api/client.ts` y `lib/api/auth.ts`: usan `withTenant("/api/proxy...", getTenant())` y `/api/auth/*`; ante `403 TENANT_MISMATCH` limpia sesión y redirige a `/<empresa>/login`.
- `proxy.ts`: deja pasar `/`, nombres reservados (para 404 en layout), `/<empresa>/login`, `/<empresa>/support/enter` y `/<empresa>/api/**`; redirige rutas protegidas sin `ferreteria_rt` a `/<empresa>/login`.
- `app/[empresa]/(app)/pickup-orders/page.tsx`, `next.config.mjs`, `.env.example`: enlace a tienda ahora usa `NEXT_PUBLIC_STOREFRONT_URL/<empresa>`.

### `storefront-frontend` (`e9a3eba`, `523a7ef`)
- Eliminado `proxy.ts` de reescritura por subdominio.
- `lib/tenant.ts` y `app/[slug]/layout.tsx`: validación contra `RESERVED_SLUGS` → **404** en nombres reservados.
- `app/page.tsx`: validación de código en la raíz `/` antes de navegar a `/<slug>`.
- `lib/api.ts`: llama al mismo origen `/api/store/<slug>...` enviando cabecera `X-Tenant: <slug>`.
- `app/api/store/[...path]/route.ts`: proxy runtime hacia `BACKEND_API_URL/api/store/...` para entorno local / peticiones directas (en prod Caddy sirve `/api/store/*` directamente al backend).
- Actualizados `next.config.mjs` y `.env.example`.

### `admin-frontend` (`5ac0915`)
- `app/api/proxy/[...path]/route.ts`: mantiene llamadas same-origin `/api/proxy/*` y restringe el reenvío únicamente a `platform-admin/*` (404 para cualquier otro prefijo).
- `lib/api/companies.ts` y `app/(app)/companies/[id]/page.tsx`: `supportUrl`, `tenantAppUrl` y `tenantStorefrontUrl` construyen `NEXT_PUBLIC_APP_URL/<slug>/support/enter`, `NEXT_PUBLIC_APP_URL/<slug>` y `NEXT_PUBLIC_STOREFRONT_URL/<slug>`.
- `lib/schemas/provisionCompany.ts`: valida también nombres reservados en el formulario de provisión.
- Actualizados `next.config.mjs` y `.env.example`.

### `marketing-frontend` (`7781054`, `7c7b71e`)
- `lib/api.ts`, `app/page.tsx`, `app/registro/page.tsx`: llamadas en el navegador a `/api/public/signup` en el mismo origen; SSR en `app/page.tsx` consulta `BACKEND_API_URL/api/public/features/catalog`. Enlaces post-registro y navegación usan `NEXT_PUBLIC_APP_URL/<slug>` (`buildAppUrl`, `buildAppLoginUrl`, `buildStorefrontUrl`).
- `app/api/public/[...path]/route.ts`: proxy runtime acotado a `signup` y `features` hacia `BACKEND_API_URL/api/public/...` (en prod Caddy enruta `/api/public/*` directo al backend).
- `components/marketing/Nav.tsx`: enlace «Ingresar» hacia `NEXT_PUBLIC_APP_URL`.
- `lib/signupSchema.ts`: rechaza nombres reservados en el alta pública.
- Actualizados `next.config.mjs` y `.env.example`.

### Despliegue (`00108dc`) — solo archivos, sin desplegar
- `deploy/Caddyfile`: cuatro hosts fijos sin comodín `*.{$DOMAIN}`:
  - `ferreteria.{$DOMAIN}` → `marketing-frontend` (`:3003`), solo `/api/public/signup*` y `/api/public/features/catalog` al backend (`:8080`), resto de `/api/*` → 404.
  - `ferreteria-app.{$DOMAIN}` → `frontend` (`:3000`), bloquea `/platform-admin*`, `/api/platform-admin*`, `/admin*`, `/api/admin*` con 404, reenvía `/api/*`, `/auth/*`, `/health` al backend (`:8080`) y deja `/<ferretería>/**` (incluyendo BFF `/<ferretería>/api/*`) a Next.js (`:3000`).
  - `ferreteria-tienda.{$DOMAIN}` → `storefront-frontend` (`:3004`), solo `/api/store/*` y `/store/*` al backend, resto de `/api/*` → 404.
  - `ferreteria-admin.{$DOMAIN}` → `admin-frontend` (`:3001`), BFF `/api/auth/*` y `/api/proxy/*` a `:3001`, `/api/platform-admin*` al backend (quitando `/api`), resto de `/api/*` → 404.
- `deploy/docker-compose.prod.yml`: `CORS_ALLOWED_ORIGINS` con los cuatro hosts exactos sin comodines; `BACKEND_API_URL: http://backend:8080` agregado a `marketing` y `storefront`.
- `deploy/deploy.sh` y `deploy/.env.example`: actualizados con `NEXT_PUBLIC_APP_URL`, `NEXT_PUBLIC_STOREFRONT_URL`, `NEXT_PUBLIC_MARKETING_URL` y sin referencias a `ferreteria-api` ni `{subdomain}.${DOMAIN}`.

### Documentación (`91e70bd`)
- Copiado ADR 0002 tal cual en `specs/adr/0002-urls-por-producto-y-empresa.md`.
- Actualizados `README.md`, `specs/BACKEND.md` y `specs/FRONTEND.md`.

---

## 3. Commits en `feat/dotnet-migration` (sin push)

1. `6c325bc` — `feat(backend): empresa por cabecera X-Tenant, nombres reservados y rutas bajo /api`
2. `7d6605b` — `feat(frontend): empresa como primer segmento de ruta, cookie por ruta y envoltorios de navegación`
3. `e9a3eba` — `feat(storefront): tienda por ruta /<ferretería> y llamadas a /api en el mismo origen`
4. `5ac0915` — `feat(admin): enlaces por ruta a app/tienda y proxy acotado a superadmin`
5. `7781054` — `feat(marketing): llamadas a /api/public en el mismo origen y enlaces a ferreteria-app`
6. `00108dc` — `chore(deploy): Caddyfile sin comodín, cuatro hosts fijos, redirecciones 301 y CORS sin comodines`
7. `91e70bd` — `docs: copiar ADR 0002 y actualizar documentación de URLs por ruta`
8. `523a7ef` — `fix(storefront): proxy de /api/store en runtime en lugar de rewrite de build`
9. `7c7b71e` — `fix(marketing): proxy de /api/public en runtime en lugar de rewrite de build`

---

## 4. Verificación y pruebas

### Backend
- `./backend/build.sh build src/Ferreteria.Api` → **OK** (0 errores, 0 warnings).
- `./backend/build.sh test` (xUnit + Testcontainers Postgres 16) → **OK**: **36 passed, 0 failed, 0 skipped** (10 de `CoreFlowTests` + 26 de `TenancyUrlTests`).

### Frontends
- **Build (`npm run build` con Next.js 16.4.6 Turbopack en `node:24-alpine`)** y **Typecheck (`tsc --noEmit`)**:
  - `frontend`: **OK** (también Vitest `npm run test`: **13 archivos, 66 tests pasando**).
  - `storefront-frontend`: **OK**.
  - `admin-frontend`: **OK**.
  - `marketing-frontend`: **OK**.
  - *(Nota de entorno: los `node_modules` del repo fueron instalados con binarios musl de `node:24-alpine`, por lo que en el host glibc `next build` nativo requirió `--webpack` o ejecutarse dentro de `node:24-alpine`, donde Turbopack compiló los 4 proyectos sin errores.)*
- **Lint (`npm run lint`)**:
  - **0 errores y 0 warnings** en todos los archivos nuevos o modificados por esta fase.
  - Los 4 frontends presentan errores de lint **preexistentes** del checkpoint anterior (`453aae5`, migración a `eslint-config-next` 16.4.6 + ESLint 9: `react-hooks/set-state-in-effect`, `react-hooks/purity` en `sidebar.tsx`, `@typescript-eslint/no-require-imports` en `tailwind.config.ts`) en archivos no tocados por esta tarea (`frontend`: 24 errores, `storefront-frontend`: 4, `admin-frontend`: 4, `marketing-frontend`: 1). No se modificaron archivos de negocio ajenos al encargo.

### Validación de despliegue (sin desplegar)
- `docker compose -f deploy/docker-compose.prod.yml config -q` → **OK**.
- `bash -n deploy/deploy.sh` → **OK**.

### Comprobación en local con `curl` (Postgres + backend + `frontend` + `storefront-frontend` + `marketing-frontend`)
Todos los contenedores temporales y `ferreteria-pg` fueron detenidos al finalizar:
- `GET http://127.0.0.1:13000/` → `200` (selector de código de ferretería).
- `GET http://127.0.0.1:13000/{admin,demo,login,dashboard,soporte}` → `404`.
- `GET http://127.0.0.1:13000/ferredev/pos` sin cookie → `307` hacia `/ferredev/login`.
- `POST http://127.0.0.1:13000/ferredev/api/auth/login` → `200` con `Set-Cookie: ferreteria_at=...; Path=/ferredev; HttpOnly; SameSite=lax` y `ferreteria_rt=...; Path=/ferredev; HttpOnly; SameSite=lax`, y JWT con claim `"tenant": "ferredev"`.
- `GET http://127.0.0.1:13000/ferredev/api/proxy/api/branches` con cookie de `Path=/ferredev` → `200`.
- `GET http://127.0.0.1:18080/api/branches` con Bearer de `ferredev` y `X-Tenant: otraferreteria` → `403` `{"code":"TENANT_MISMATCH",...}`.
- `GET http://127.0.0.1:13004/ferredev` → `200`; `GET /admin` → `404`; `GET http://127.0.0.1:13004/api/store/ferredev` con `X-Tenant: ferredev` → `200` (`{"name":"FerreDev",...}`).
- `GET http://127.0.0.1:13003/api/public/features/catalog` → `200`.

---

## 5. Redirecciones 301 mantenidas y limitaciones sin comodín

- **Sí mantenidas en `deploy/Caddyfile` (hosts fijos cubiertos por el certificado `*.gaedet.com`)**:
  - `https://ferreteria-web.gaedet.com/*` → `301 https://ferreteria.gaedet.com{uri}`.
  - `https://ferreteria-api.gaedet.com/signup*` y `/features*` → `301 https://ferreteria.gaedet.com/api/public{uri}`.
  - `https://ferreteria-api.gaedet.com/store/*` → `301 https://ferreteria-tienda.gaedet.com/api{uri}`.
  - `https://ferreteria-api.gaedet.com/health` → `301 https://ferreteria-app.gaedet.com/health`.
- **No se puede mantener de forma genérica sin comodín**:
  - `<empresa>.gaedet.com` → `ferreteria-app.gaedet.com/<empresa>`: mantenerla de forma genérica exigiría conservar un bloque comodín `https://*.gaedet.com` en el `Caddyfile` (y el registro DNS comodín `*.gaedet.com` en Cloudflare), lo cual viola directamente el ADR 0002 porque vuelve a acaparar el dominio compartido con veterinaria y hotel.
  - Si existen subdominios de empresas antiguas ya publicados que necesiten redirección durante una ventana de transición, deben agregarse como bloques de host fijo individuales en Caddy (o mediante *Redirect Rules* puntuales en Cloudflare) uno por cada slug legado, nunca con comodín.

---

## 6. Pendientes

1. **DNS en Cloudflare (al desplegar)**: eliminar el registro comodín `*.gaedet.com` y asegurar registros fijos en nube naranja para `ferreteria`, `ferreteria-app`, `ferreteria-tienda` y `ferreteria-admin` (más `ferreteria-web` y `ferreteria-api` temporalmente mientras se mantengan sus 301).
2. **Despliegue**: correr `deploy/deploy.sh` cuando corresponda en la ventana de despliegue (no ejecutado en esta sesión según indicación).
3. **Limpieza de lint preexistente**: corregir en una sesión aparte los avisos/errores introducidos en el commit `453aae5` al actualizar a ESLint 9 / React 19 en los 4 frontends (`react-hooks/set-state-in-effect`, `react-hooks/purity` en `sidebar.tsx`, `require()` en `tailwind.config.ts`).
4. **Empresa `demo`**: el slug `demo` quedó reservado en backend y frontend; si más adelante se desea exponer una empresa de demostración en `ferreteria-app.gaedet.com/demo`, habrá que provisionarla por seed interno (saltando la validación pública) y excluir `demo` solo de la lista de 404 del frontend manteniendo el bloqueo en alta pública/admin.
