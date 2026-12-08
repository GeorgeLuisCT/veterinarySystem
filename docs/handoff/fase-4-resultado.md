# Resultado de la Fase 4 — Panel de superadmin `vet-admin` (`vet-admin.gaedet.com`)

Fase completada y verificada de extremo a extremo:
- **Panel `vet-admin/`** (Next.js 15 + React 19 + TypeScript + Tailwind 4 + `lucide-react` + `qrcode`): `npm run lint` y `npm run build` con **0 errores y 0 advertencias**.
- **Sesión en cookie `httpOnly`** (`vet_admin_token`) gestionada exclusivamente desde rutas server-side de Next (`/api/session/login`, `/api/session/logout`) y proxy `/api/platform/[...path]` que inyecta `Authorization: Bearer` y limpia la cookie ante `401` (incluido `session_revoked`).
- **Verificación en vivo en puerto `3102`**: 49/49 comprobaciones automatizadas en verde (redirecciones de `middleware.ts`, login sin 2FA y con 2FA TOTP sobre miembro temporal, restricción `SUPPORT` → `403 platform_owner_only`, revocación `401 session_revoked`, carga real de todas las pantallas a través del proxy, impersonación y limpieza posterior). Servidor de desarrollo de `vet-admin` detenido al cerrar y puerto `3102` libre.
- **App de clínicas (`veterinarysystemfront/`)**: soporte mínimo para `#impersonate=<token>` en `/<clínica>/login` y banner persistente «Sesión de soporte activa» en el panel mientras el token tenga el claim `impersonated_by`, verificado en vivo contra `http://localhost:3100/coryvet/dashboard`.

---

## 1. Archivos tocados

### Nueva app `vet-admin/`
- **Configuración y despliegue**:
  - `vet-admin/package.json` — Mismas versiones base que `vet-public/` (`next ^15.5.14`, `react ^19.2.4`, `tailwindcss ^4.2.2`, `lucide-react ^0.511.0`) más `qrcode ^1.5.4` y `@types/qrcode` para generar el QR del 2FA localmente sin servicios externos; puerto `3102`.
  - `vet-admin/next.config.mjs` — `output: 'standalone'`, `poweredByHeader: false` y `rewrites.fallback` de `/api/:path*` → `${API_PROXY_URL}/api/:path*` (`http://localhost:8085` por omisión) sin interferir con los Route Handlers locales de `/api/session/*` y `/api/platform/[...path]`.
  - `vet-admin/postcss.config.mjs`, `vet-admin/tsconfig.json`, `vet-admin/.eslintrc.json`, `vet-admin/.gitignore`, `vet-admin/.dockerignore`, `vet-admin/.env.example`, `vet-admin/public/.gitkeep`.
  - `vet-admin/Dockerfile` — Build multi-etapa standalone en puerto `3102` con `ARG NEXT_PUBLIC_APP_URL`.
- **Sesión, middleware, tipos y cliente API**:
  - `vet-admin/src/lib/session-cookie.ts` — Manejo de cookie `httpOnly` (`vet_admin_token`, `SameSite=Lax`, `Secure` automático en HTTPS), validación de expiración/claim `is_superadmin` en Edge runtime y URL destino `API_PROXY_URL`.
  - `vet-admin/src/middleware.ts` — Protege todas las rutas salvo `/login`, `/api/*` y activos estáticos; redirige a `/login?next=...` sin sesión y de `/login` a `/` si la sesión está vigente.
  - `vet-admin/src/app/api/session/login/route.ts` — `POST /api/session/login`: autentica contra `/api/platform/auth/login`, guarda el JWT en la cookie `httpOnly` y devuelve `{ name, email, role, totpEnabled }` sin exponer el token al navegador.
  - `vet-admin/src/app/api/session/logout/route.ts` — `POST /api/session/logout`: elimina la cookie `httpOnly`.
  - `vet-admin/src/app/api/platform/[...path]/route.ts` — Proxy de `/api/platform/*` que inyecta `Authorization: Bearer <cookie>`, reenvía `X-Forwarded-For` y limpia la cookie ante respuestas `401`.
  - `vet-admin/src/lib/types.ts` — Tipos TypeScript alineados con los DTOs de las fases 1–3.
  - `vet-admin/src/lib/format.ts` — Formato en soles (`es-PE`), fechas en zona horaria `America/Lima`, etiquetas y tonos semánticos de estados.
  - `vet-admin/src/lib/api.ts` — Cliente fetch tipado con manejo centralizado de `429` y redirección automática a `/login?reason=...` ante `401` (incluido `session_revoked`).
- **Estilos, shell y componentes compartidos (`DESIGN_STANDARDS.md`)**:
  - `vet-admin/src/app/globals.css` — Mismos tokens de tema claro y oscuro de `veterinarysystemfront` / `vet-public`.
  - `vet-admin/src/app/layout.tsx` y `vet-admin/src/app/(panel)/layout.tsx`.
  - `vet-admin/src/components/AuthContext.tsx` — Contexto del operador autenticado (`/api/platform/me`), indicador `isOwner` y cierre de sesión.
  - `vet-admin/src/components/AdminShell.tsx` — Barra lateral (`--sidebar`) con marca «Gaedet Vet · Administración», menú adaptado a `OWNER` vs `SUPPORT`, drawer móvil y alternador de tema.
  - `vet-admin/src/components/ui/ThemeToggle.tsx`, `vet-admin/src/components/ui/primitives.tsx`, `vet-admin/src/components/ui/Modal.tsx` (`Modal` y `ConfirmationDialog`, sin `window.confirm` ni `alert`).
- **Pantallas**:
  - `vet-admin/src/app/login/page.tsx`
  - `vet-admin/src/app/(panel)/page.tsx`
  - `vet-admin/src/app/(panel)/clinics/page.tsx`
  - `vet-admin/src/app/(panel)/clinics/[id]/page.tsx`
  - `vet-admin/src/app/(panel)/clinics/[id]/components/ClinicAddonsSection.tsx`
  - `vet-admin/src/app/(panel)/clinics/[id]/components/ManualActivationModal.tsx`
  - `vet-admin/src/app/(panel)/plans/page.tsx`
  - `vet-admin/src/app/(panel)/payments/page.tsx`
  - `vet-admin/src/app/(panel)/audit/page.tsx`
  - `vet-admin/src/app/(panel)/team/page.tsx`
  - `vet-admin/src/app/(panel)/account/page.tsx`
  - `vet-admin/src/app/(panel)/system/page.tsx`

### App de clínicas (`veterinarysystemfront/`) — solo impersonación
- `veterinarysystemfront/src/services/session.ts` — Agregado `getImpersonatedBy(token?)` para leer el claim `impersonated_by` del JWT (compatible con SSR y cliente).
- `veterinarysystemfront/src/app/[empresa]/login/components/login-form.tsx` — Detecta `#impersonate=<token>` en `/<clínica>/login`, guarda el token con `setSessionToken`, limpia el fragmento de la URL con `history.replaceState` y entra al panel (`/<clínica>/dashboard`).
- `veterinarysystemfront/src/app/[empresa]/dashboard/layout.tsx` — Lee el claim `impersonated_by` de la cookie `token` en servidor y lo pasa a `DashboardContent`.
- `veterinarysystemfront/src/app/[empresa]/dashboard/dashboard-content.tsx` — Muestra el aviso persistente «Sesión de soporte activa (<correo>)» con botón «Salir de soporte» mientras el token tenga `impersonated_by`.

### Documentación
- `docs/plan-superadmin-y-web-publica.md` — Fase 4 marcada como `hecho`.
- `docs/handoff/fase-4-resultado.md` — Este documento.

---

## 2. Pantallas implementadas en `vet-admin`

| Ruta | Contenido y permisos |
|---|---|
| `/login` | Inicio de sesión con correo y contraseña; segundo paso automático ante `401 two_factor_required` para ingresar el código TOTP de 6 dígitos; avisos para `429` y `session_revoked`. |
| `/` (Resumen) | Totales por estado efectivo, nuevas del mes, MRR en soles, distribución por plan, gráfico de barras de altas de los últimos 30 días, pruebas por vencer en 7 días y últimas altas. |
| `/clinics` (Clínicas) | Lista paginada con búsqueda (nombre, slug, correo, RUC), filtro por estado efectivo y ordenamiento; modal de alta manual (`POST /api/platform/tenants`). |
| `/clinics/[id]` (Detalle) | Edición de datos y notas internas; estado con suspender (con motivo, solo OWNER) y reactivar (solo OWNER); extender prueba (1–90 días); cerrar sesiones; impersonar (pide motivo y abre `NEXT_PUBLIC_APP_URL/<slug>/login#impersonate=<token>` en nueva pestaña); usuarios con habilitar/deshabilitar; sucursales; lo contratado (módulos, límites, barras de uso y ajuste manual sin cobro para OWNER); historial de suscripciones; activación manual (OWNER); pagos de la clínica con reembolso (OWNER); auditoría filtrada de la clínica con visor JSON. |
| `/plans` (Planes y módulos) | Plan base y catálogo de módulos extra. `OWNER` puede crear, editar y activar/retirar planes y módulos, incluyendo el editor dinámico de tramos (`Graduated`) y niveles (`Levels`); `SUPPORT` ve en modo solo lectura. |
| `/payments` (Pagos) | Listado global paginado con búsqueda y filtro por estado; enlace a cada clínica; reembolso con `ConfirmationDialog` propio (solo `OWNER`, nunca `window.confirm`). |
| `/audit` (Auditoría) | Filtros por acción, actor, clínica y rango de fechas, con paginación y modal de detalle del JSON (`metadata`). |
| `/team` (Equipo) | Visible y accesible solo para `OWNER` (oculto en navegación para `SUPPORT`, con aviso de acceso restringido si ingresa por URL): listado, alta, edición (nombre, rol, habilitar/deshabilitar), restablecimiento de contraseña y eliminación de 2FA. |
| `/account` (Mi cuenta) | Datos del operador y gestión de 2FA TOTP: configuración con QR generado localmente desde `otpauth://` + clave manual copiable, confirmación con código de 6 dígitos y desactivación con código. |
| `/system` (Sistema) | Versión, entorno, estado y latencia de BD, uptime, hora del servidor, pagos simulados, migraciones de `platform` y estado de migración por cada schema de clínica, última ejecución del job de facturación y botón para ejecutarlo manualmente (`OWNER`, con confirmación). |

---

## 3. Ajustes de backend

**Ninguno.** Todos los contratos de `/api/platform/*` construidos en las fases 1 y 2 cubrieron por completo el panel `vet-admin`, y no se modificó ningún contrato usado por `vet-public`.

---

## 4. Pruebas y verificación

### Compilación y lint
| Proyecto | Comando | Resultado | Detalle |
|---|---|---|---|
| `vet-admin/` | `npm run lint` | PASS | `No ESLint warnings or errors`. |
| `vet-admin/` | `npm run build` | PASS | Compilación de producción, tipos TypeScript y 14/14 rutas + middleware limpios. |
| `veterinarysystemfront/` | `npx eslint` sobre los 4 archivos modificados | PASS | 0 errores y 0 advertencias en `session.ts`, `login-form.tsx`, `dashboard/layout.tsx` y `dashboard-content.tsx`. |
| `veterinarysystemfront/` | `npx tsc --noEmit` | PASS | 0 errores de TypeScript en todo el proyecto. |
| `veterinarysystemfront/` | `npm run lint` / `npm run build` | OBS (preexistente) | `next build` compila los bundles (`✓ Compiled successfully`), pero falla en la fase de ESLint por 2 imports sin usar **preexistentes** en commit `a5a7398` fuera del alcance de esta fase: `GeoZoneType` en `src/app/[empresa]/dashboard/fieldwork/types/geo-zone-request.ts:2` y `FieldTaskPriority` en `src/app/[empresa]/dashboard/fieldwork/types/task-request.ts:2`. No se tocaron para respetar la restricción de alcance sobre `veterinarysystemfront/`. |

### Pruebas en vivo contra `vet-admin` (`http://localhost:3102`) y `veterinarysystemfront` (`http://localhost:3100`)
| Prueba | Resultado | Detalle |
|---|---|---|
| Redirección sin sesión en `/`, `/clinics`, `/plans`, `/payments`, `/audit`, `/team`, `/account`, `/system` | PASS | Todas responden `307` → `/login` (con `?next=...`). `/login` responde `200`. |
| Proxy `/api/platform/dashboard` sin sesión | PASS | `401 Unauthorized`. |
| Login `OWNER` (`super@vet.local`) vía `/api/session/login` | PASS | `200 OK`, fija cookie `vet_admin_token` con `HttpOnly`, respuesta JSON sin token crudo. |
| Páginas autenticadas (`/`, `/clinics`, `/clinics/{coryvetId}`, `/plans`, `/payments`, `/audit`, `/team`, `/account`, `/system`) | PASS | Todas `200 OK`; `/login` con sesión redirige `307` → `/`. |
| Carga real por proxy con cookie `httpOnly` (`/me`, `/dashboard`, `/tenants`, `/tenants/{id}`, `/subscriptions`, `/entitlements`, `/plans`, `/addons`, `/payments`, `/audit-log`, `/team`, `/system`) | PASS | Todas `200 OK` devolviendo datos reales de `vet_api_dev` (`coryvet`, `patitas`, plan `clinica`, 8 módulos). |
| Alta de miembro temporal `SUPPORT` (`qa-fase4-temp@vet.local`) y control de rol | PASS | `201 Created`; con sesión `SUPPORT`, `GET /api/platform/team` devuelve `403 platform_owner_only`. |
| Flujo 2FA TOTP completo sobre miembro temporal | PASS | `POST /me/2fa/setup` → `otpauth://...`; `POST /me/2fa/enable` con código TOTP válido → `200`; login sin código → `401 two_factor_required`; login con código válido → `200` (`totpEnabled: true`). |
| Revocación de sesión (`session_revoked`) | PASS | Al deshabilitar al miembro temporal desde `OWNER`, su sesión previa recibe `401 session_revoked` y el proxy envía `Set-Cookie: vet_admin_token=; Max-Age=0`. |
| Impersonación de `coryvet` + verificación en `veterinarysystemfront` (`3100`) | PASS | `POST /api/platform/tenants/{id}/impersonate` devuelve JWT con `impersonated_by: "super@vet.local"`; `GET http://localhost:3100/coryvet/dashboard` con cookie `token=<jwt>` responde `200 OK` y pasa `impersonatedBy: "super@vet.local"` a `DashboardContent`. |
| Cierre de sesión (`/api/session/logout`) | PASS | Limpia cookie; petición siguiente a `/api/platform/me` responde `401`. |
| Limpieza de BD y apagado del servidor | PASS | Eliminado el miembro temporal `qa-fase4-temp@vet.local` y sus registros de auditoría de prueba; `coryvet` y `patitas` intactas (`ACTIVE`); `super@vet.local` intacto (`OWNER`, 2FA inactivo); servidor dev de `vet-admin` detenido y puerto `3102` libre. |

---

## 5. Pendientes / consideraciones para fases siguientes

- **Fase 6 (Facturación en la app de la clínica)** y **Fase 7 (Despliegue)**: siguen pendientes en `docs/plan-superadmin-y-web-publica.md`.
- **Nginx en Fase 7 para `vet-admin.gaedet.com`**: dado que la sesión del superadmin vive en una cookie `httpOnly` leída por los Route Handlers de Next.js (`/api/session/*` y `/api/platform/[...path]`), en el despliegue con Nginx todo el tráfico de `vet-admin.gaedet.com` (incluidos `/api/session/*` y `/api/platform/*`) debe enrutarse al contenedor `vet-admin:3102`, el cual a su vez se comunica por la red interna de Docker con el backend mediante `API_PROXY_URL` (por ejemplo `http://vet_api:8085`). Así el token nunca sale de la cookie `httpOnly` ni se expone ninguna otra ruta `/api/*` del backend.
- **Limpieza menor en `veterinarysystemfront/`**: cuando se intervenga `veterinarysystemfront/` en Fase 6, conviene eliminar los dos imports sin usar preexistentes (`fieldwork/types/geo-zone-request.ts:2` y `fieldwork/types/task-request.ts:2`) para que `npm run lint` y `npm run build` vuelvan a pasar completos sin errores.
