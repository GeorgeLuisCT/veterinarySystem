# Resultado de las Fases 3 y 5 — API pública con registro y web pública `vet-public` (`vet.gaedet.com`)

Fases completadas, compiladas y verificadas de extremo a extremo:
- **Backend (.NET 10 en `vet_api_dev`)**: 0 errores, 30/30 pruebas unitarias en verde (`VetSaas.Tests`), todos los endpoints públicos probados con `curl` y verificación de auditoría en `platform.platform_audit_logs`.
- **Web pública (`vet-public/`, Next.js 15 + React 19 + TypeScript + Tailwind 4)**: `npm run lint` y `npm run build` sin errores ni advertencias; verificación en vivo en puerto `3101` (todas las rutas `200`, proxy `/api/*` y registro de punta a punta con posterior limpieza de datos de prueba). Servidor de desarrollo de `vet-public` detenido al cerrar.

---

## 1. Archivos tocados

### Backend (Fase 3)
- **Creado**: `backend/src/VetSaas/Modules/Platform/PublicPlatformModule.cs` — DTOs (`PublicSignupRequest`, `PublicSignupResponse`, `SlugAvailabilityResponse`), servicio `IPublicPlatformService` / `PublicPlatformService` (validación completa de registro, comprobación de disponibilidad de slug, límites por IP con `AttemptLimiter`, aprovisionamiento en prueba gratis vía `ITenantProvisioner` y auditoría `tenant.signup` con actor «registro público») y endpoints `PublicPlatformEndpoints` (`/api/public/plans`, `/api/public/plans/quote`, `/api/public/signup/slug-available`, `/api/public/signup`).
- **Modificado**: `backend/src/VetSaas/Shared/Infrastructure/Security/AccessRules.cs` — Declaradas explícitamente anónimas las rutas públicas de plataforma `/api/public/plans`, `/api/public/plans/**`, `/api/public/signup` y `/api/public/signup/**`.
- **Modificado**: `backend/src/VetSaas/Shared/Infrastructure/Tenancy/TenantRegistry.cs` — Excluidas `/api/public/plans` y `/api/public/signup` de la resolución anónima de clínica en `TenantMiddleware` para que funcionen sin `X-Tenant` (sin afectar `/api/public/company`, `/api/public/branches`, `/api/public/clinical-history/**` ni `/api/public/appointments/request`, que siguen exigiendo empresa).
- **Modificado**: `backend/src/VetSaas/Shared/Infrastructure/Tenancy/TenantProvisioner.cs` — Añadido campo opcional `AdminName` en `NewTenant` y alineado el mínimo de contraseña a 10 caracteres (la política completa de ≥ 10 caracteres con mayúscula y número se valida en `PublicPlatformService`).
- **Modificado**: `backend/src/VetSaas/Modules/Users/Infrastructure/CoreTenantSeeder.cs` — Uso de `AdminName` (separado en nombre y apellidos) y `ContactPhone` al crear el empleado administrador inicial de la clínica.
- **Modificado**: `backend/src/VetSaas/ModuleRegistration.cs` — Registro de `IPublicPlatformService` / `PublicPlatformService` y mapeo de `app.MapPublicPlatformEndpoints()`.

### Web pública `vet-public/` (Fase 5)
- Configuración y despliegue:
  - `vet-public/package.json` (Next.js 15, React 19, TypeScript, Tailwind 4, `lucide-react`; puerto `3101`)
  - `vet-public/next.config.mjs` (`output: 'standalone'`, `rewrites` de `/api/:path*` → `${API_PROXY_URL}/api/:path*`, por defecto `http://localhost:8085`)
  - `vet-public/postcss.config.mjs`, `vet-public/tsconfig.json`, `vet-public/.eslintrc.json`
  - `vet-public/Dockerfile`, `vet-public/.dockerignore`, `vet-public/.env.example`, `vet-public/public/.gitkeep`
- Estilos y librería:
  - `vet-public/src/app/globals.css` — Tokens de tema claro y oscuro idénticos a `veterinarysystemfront/src/styles/globals.css` y alineados con `DESIGN_STANDARDS.md`.
  - `vet-public/src/lib/site.ts` — Configuración por variables de entorno (`NEXT_PUBLIC_SITE_URL`, `NEXT_PUBLIC_APP_URL`, `NEXT_PUBLIC_CONTACT_EMAIL`, `NEXT_PUBLIC_WHATSAPP_NUMBER`, `NEXT_PUBLIC_WHATSAPP_DISPLAY`, redes opcionales) y lista de slugs reservados sincronizada con `TenantSchema`.
  - `vet-public/src/lib/plans.ts` — Cliente tipado de `/api/public/plans` y `/api/public/plans/quote`, formato en soles (`es-PE`) y cálculo local de vista previa instantánea respaldado por la cotización del backend.
  - `vet-public/src/lib/features.ts` — Catálogo de funcionalidades reales presentes hoy en `veterinarysystemfront`, diferenciando lo incluido en el plan base de los módulos extra.
- Componentes:
  - `vet-public/src/components/Header.tsx`, `Footer.tsx`, `ThemeToggle.tsx`
  - `vet-public/src/components/DashboardMock.tsx` (ilustración clínica sobria usando tokens del sistema)
  - `vet-public/src/components/PlanCard.tsx`, `TierBadge.tsx`
  - `vet-public/src/components/PricingClient.tsx` (calculadora interactiva: plan base + usuarios/sucursales extra + módulos + ciclo mensual/anual, cotizada contra `/api/public/plans/quote`)
  - `vet-public/src/components/SignupForm.tsx` (formulario de alta con sugerencia automática y validación en vivo de slug, vista previa `vet-app.gaedet.com/<slug>`, reglas de contraseña y pantalla de éxito con enlace al login)
- Páginas y SEO:
  - `vet-public/src/app/layout.tsx`
  - `vet-public/src/app/page.tsx` (`/`)
  - `vet-public/src/app/funcionalidades/page.tsx` (`/funcionalidades`)
  - `vet-public/src/app/precios/page.tsx` (`/precios`)
  - `vet-public/src/app/registro/page.tsx` (`/registro`)
  - `vet-public/src/app/contacto/page.tsx` (`/contacto`)
  - `vet-public/src/app/terminos/page.tsx` (`/terminos`)
  - `vet-public/src/app/privacidad/page.tsx` (`/privacidad`)
  - `vet-public/src/app/robots.ts`, `sitemap.ts`, `opengraph-image.tsx`

### App de clínicas y documentación
- **Modificado**: `veterinarysystemfront/src/app/page.tsx` — Agregado únicamente el enlace «¿Aún no tienes cuenta? Prueba gratis» apuntando a `NEXT_PUBLIC_PUBLIC_SITE_URL` (`http://localhost:3101/registro` en local).
- **Modificado**: `docs/plan-superadmin-y-web-publica.md` — Fases 3 y 5 marcadas como `hecho`.
- **Creado**: `docs/handoff/fase-3-5-resultado.md` — Este documento.

---

## 2. Endpoints públicos de plataforma (Fase 3)

> Todos son anónimos, no requieren `X-Tenant` ni token, devuelven JSON plano sin sobre y respetan el formato de error `{"error", "message", "code"}`.

### `GET /api/public/plans`
Devuelve el plan base activo, lista de planes activos y catálogo de módulos activos a la venta (`PlansCatalogResponse`, reutilizando `IPlanService.ListPublicAsync` e `IAddonService.ListPublicAsync`).

### `POST /api/public/plans/quote`
Reutiliza `IAddonService.QuoteAsync` / `PricingCalculator`:
- Request: `{ "planCode": "clinica", "cycle": "Yearly", "addons": [{ "code": "fieldwork", "quantity": 1 }, ...] }`
- Response `200 OK`: `{ planCode, planName, currency, cycle, lines, subtotal, bundleDiscount, monthly, periodMonths, periodTotal }`.

### `GET /api/public/signup/slug-available?slug=<valor>`
- Límite de intentos: **30 consultas por IP cada 10 minutos** (`AttemptLimiter`, clave `public-slug-check-ip:<ip>` → `429`).
- Response `200 OK`: `{ "available": true, "reason": null }` o `{ "available": false, "reason": "..." }` (formato inválido, slug reservado en `TenantSchema.ReservedSlugs` o ya ocupado en `platform.tenants`).

### `POST /api/public/signup`
- Request:
  ```json
  {
    "clinicName": "Clínica San Francisco",
    "slug": "san-francisco",
    "adminName": "Dra. Lucía Paredes",
    "adminEmail": "lucia@sanfrancisco.pe",
    "adminUsername": "admin",
    "adminPassword": "Password123",
    "phone": "987654321",
    "ruc": "20123456789",
    "branchName": "Sede Central",
    "branchLocation": "Av. Ejército 123",
    "acceptTerms": true
  }
  ```
- Validaciones: términos aceptados, nombre de clínica y administrador obligatorios, formato y lista reservada de slug (`TenantSchema`), disponibilidad (`409`), correo válido, usuario válido (3–60 caracteres), contraseña ≥ 10 caracteres con al menos una mayúscula y un número, RUC opcional de 11 dígitos numéricos.
- Límite de intentos: **5 intentos por IP por hora** (`AttemptLimiter`, clave `public-signup-ip:<ip>` → `429`).
- Aprovisionamiento: crea la clínica vía `ITenantProvisioner.CreateAsync` en estado `TRIAL` (`Billing:TrialDays = 14`).
- Auditoría: registra `tenant.signup` con `actor_email = "registro público"`.
- Response `201 Created`:
  ```json
  {
    "slug": "san-francisco",
    "loginUrl": "/san-francisco/login",
    "trialEndsAt": "2026-12-14T00:38:25.21805"
  }
  ```

---

## 3. Páginas de `vet-public/` (Fase 5)

| Ruta | Propósito |
|---|---|
| `/` | Propuesta de valor de Gaedet Vet, flujo diario, pilares, resumen de módulos (plan base vs extra), maqueta sobria del panel clínico y vista rápida de precios en soles (sin clientes ni testimonios inventados). |
| `/funcionalidades` | Detalle de las funcionalidades existentes hoy en la app (agenda y recordatorios, clientes/pacientes, historia clínica y consultorio, ventas y caja, inventario y kardex, finanzas, portal del cliente, multi-sucursal) y módulos extra marcados con badge y precio (laboratorio, hospitalización y quirófano, peluquería, veterinaria de campo, reportes avanzados, citas en línea). |
| `/precios` | Calculadora interactiva (plan base + usuarios/sucursales extra + módulos opcionales + ciclo mensual/anual), conectada a `GET /api/public/plans` y `POST /api/public/plans/quote`, más preguntas frecuentes. |
| `/registro` | Formulario de alta de clínica con sugerencia de slug, verificación de disponibilidad en vivo, vista previa `vet-app.gaedet.com/<slug>`, reglas de contraseña, datos opcionales colapsables y pantalla de éxito con enlace al login de la nueva clínica. |
| `/contacto` | Canales de atención (WhatsApp y correo electrónico configurables por variables de entorno + horario Perú), sin backend de mensajes. |
| `/terminos` | Borrador base de términos de servicio (Perú) con aviso visible de revisión legal pendiente. |
| `/privacidad` | Borrador base de política de privacidad (Ley N° 29733) con aviso visible de revisión legal pendiente. |
| `/robots.txt`, `/sitemap.xml`, `/opengraph-image` | SEO básico, mapa del sitio e imagen Open Graph dinámica. |

---

## 4. Resultados de pruebas

### Backend (`vet_api_dev` en `http://localhost:8085`)
| Prueba | Resultado | Detalle |
|---|---|---|
| Compilación `vet_api_dev` | PASS | `0 Warning(s)`, `0 Error(s)`. |
| Pruebas unitarias (`VetSaas.Tests`, Release) | PASS | **30/30** en verde. |
| `GET /api/public/plans` sin cabeceras | PASS | `200 OK`, devuelve plan base `clinica` (S/ 79) y 8 módulos activos. |
| `POST /api/public/plans/quote` sin cabeceras | PASS | `200 OK`, aplica bloques de usuarios, 10 % de descuento por 3+ módulos y ciclo anual (×10). |
| Aislamiento del portal de clínicas (`/api/public/company`) | PASS | Sin `X-Tenant` → `400`; con `X-Tenant: coryvet` → `200 OK`. |
| `GET /api/public/signup/slug-available` | PASS | `prueba-f3` → `true`; `admin` (reservado), `coryvet` (ocupado), `a` y `1bad` (formato) → `false` con `reason`. |
| `POST /api/public/signup` + login posterior | PASS | `201 Created` (`loginUrl: "/prueba-f3/login"`); `POST /api/auth/login` con `X-Tenant: prueba-f3` → `200 OK` y `GET /api/user/info` devolvió nombre, correo, teléfono y sede inicial correctamente. |
| Auditoría `tenant.signup` | PASS | Verificada fila en `platform.platform_audit_logs` con `actor_email = "registro público"`. |
| Validaciones de rechazo | PASS | Slug reservado (`400`), slug repetido (`409`), contraseña débil sin mayúscula o corta (`400`), términos no aceptados (`400`). |
| Límite de intentos | PASS | `POST /api/public/signup`: 5 intentos permitidos, 6.º → `429`. `GET /api/public/signup/slug-available`: 30 consultas permitidas, 31.ª → `429`. |
| Limpieza de BD | PASS | Eliminados schema `t_prueba_f3`, fila en `platform.tenants` y auditoría de prueba; quedan intactas `coryvet` y `patitas`. |

### Web pública (`vet-public/` en `http://localhost:3101`) y app de clínicas
| Prueba | Resultado | Detalle |
|---|---|---|
| `npm run lint` | PASS | `No ESLint warnings or errors`. |
| `npm run build` | PASS | Compilación de producción y tipos TypeScript limpios (13/13 páginas generadas). |
| Todas las rutas en `npm run dev` (3101) | PASS | `200 OK` en `/`, `/funcionalidades`, `/precios`, `/registro`, `/contacto`, `/terminos`, `/privacidad`, `/robots.txt`, `/sitemap.xml` y `/opengraph-image`. |
| SSR en `/precios` | PASS | Renderiza el catálogo vivo (`Plan Clínica`) desde el backend. |
| Proxy `/api/*` y registro de punta a punta | PASS | `GET /api/public/plans` (`200`), `POST /api/public/plans/quote` (`200`), `GET /api/public/signup/slug-available` (`200`), `POST /api/public/signup` (`201`, clínica `e2e-vet-public`), login en `/api/auth/login` con `X-Tenant: e2e-vet-public` (`200`) y posterior borrado de schema/fila/auditoría. |
| Enlace en raíz de `veterinarysystemfront` (`3100`) | PASS | Confirmado enlace a `http://localhost:3101/registro` en `http://localhost:3100/`. |
| Apagado del servidor dev | PASS | Proceso detenido y puerto `3101` verificado libre. |

---

## 5. Pendientes / consideraciones para fases siguientes

- **Fase 4 (`vet-admin`) y Fase 6 (facturación en `veterinarysystemfront`)**: siguen pendientes según `docs/plan-superadmin-y-web-publica.md`.
- **Fase 7 (Despliegue)**: integrar el servicio `vet-public` (su `Dockerfile` ya está listo en modo `standalone` en el puerto `3101`) dentro de `docker-compose.yml` y configurar `nginx/nginx.conf` para el host `vet.gaedet.com` exponiendo únicamente `/api/public/plans*` y `/api/public/signup*` en `/api/*` (ADR 0002).
- **Revisión legal y datos comerciales reales**: reemplazar los valores por defecto de contacto (`NEXT_PUBLIC_CONTACT_EMAIL`, `NEXT_PUBLIC_WHATSAPP_NUMBER`, `NEXT_PUBLIC_WHATSAPP_DISPLAY`) al desplegar y hacer revisar los textos de `/terminos` y `/privacidad`.
