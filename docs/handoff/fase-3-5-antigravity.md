# Encargo: Fases 3 y 5 (API pública con registro y web pública `vet.gaedet.com`)

Leer antes de empezar: `docs/plan-superadmin-y-web-publica.md`, `docs/handoff/fase-1-resultado.md`, `docs/handoff/fase-2-resultado.md`,
`docs/adr/0002-urls-por-producto-y-empresa.md` y `veterinarysystemfront/DESIGN_STANDARDS.md`.
Referencia SOLO LECTURA (no modificar nada fuera de este repositorio):
`/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/frontend-public/` (estructura, páginas, calculadora de precios),
`/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/specs/hotel_saas_consolidado.md` (sección de la web pública) y el registro de
`/home/george/Desktop/SoftwareProyects/GaedetHardwareStore/gaedet-hardware-store/marketing-frontend/app/registro/`.

Reglas: no hacer commits, no tocar otros repositorios, no revertir cambios ajenos. Backend con las convenciones de las fases 1 y 2.
No tocar la app de las clínicas (`veterinarysystemfront/`) salvo lo que se pide abajo en el punto B5.

## A. Backend: API pública (fase 3)
1. `GET /api/public/plans` (plan base + catálogo de módulos activos a la venta) y `POST /api/public/plans/quote`, anónimos, reutilizando
   `IPlanService`/`IAddonService`/`Pricing` de la fase 2. Ojo: hoy `/api/public/**` exige empresa (filtro del grupo en
   `Modules/PublicPortal/PublicPortalModule.cs` y `TenantMiddleware`); estas rutas son de la PLATAFORMA, no de una clínica: deben funcionar
   sin `X-Tenant`. Elegir una ruta que no pase por ese filtro (p. ej. `/api/public/platform/plans`) o excluirlas explícitamente, y
   declararlas anónimas en `AccessRules`.
2. `POST /api/public/signup`: `{ clinicName, slug, adminName, adminEmail, adminUsername, adminPassword, phone?, ruc?, branchName?,
   branchLocation?, acceptTerms }`. Crea la clínica con `ITenantProvisioner` en prueba gratis. Validaciones: slug con el mismo formato y
   lista de reservados (`TenantSchema`), disponibilidad, contraseña ≥ 10 con mayúscula y número, correo válido, términos aceptados.
   Límite de intentos con `AttemptLimiter`: 5 altas por IP por hora. Respuesta `{ slug, loginUrl: "/<slug>/login", trialEndsAt }`.
   Auditar (`tenant.signup`, actor «registro público»).
3. `GET /api/public/signup/slug-available?slug=` → `{ available, reason? }` (con límite de intentos por IP; no debe servir para enumerar
   a gran velocidad).
4. Probar con curl: planes y cotización sin cabeceras, registro correcto (y luego login en `/api/auth/login` con `X-Tenant`), slug
   reservado, slug repetido, contraseña débil, límite de intentos. Borrar al final las clínicas de prueba (schema y fila).

## B. Web pública (fase 5): nueva app `vet-public/` en la raíz del repositorio
1. Next.js 15 + React 19 + TypeScript + Tailwind 4 + lucide-react, como el `frontend-public` del hotel. Mismo lenguaje visual que la app
   de la veterinaria (`veterinarysystemfront/DESIGN_STANDARDS.md` y sus colores de tema, con modo oscuro). Marca: «Gaedet Vet».
   Todo en español (Perú), precios en soles.
2. Páginas: `/` (propuesta de valor, módulos, maquetas del panel; sin testimonios ni clientes inventados), `/funcionalidades` (lo que la app hace HOY: agenda y recordatorios, historia clínica, consultorio, laboratorio,
   hospitalización y quirófano, peluquería, veterinaria de campo, ventas y caja, inventario, finanzas, reportes, portal del cliente con
   historial y solicitud de citas, multi-sucursal; revisar `veterinarysystemfront/src/config` y las rutas de la app para no inventar nada;
   lo que se vende como módulo extra, marcado así), `/precios` (calculadora: plan base + módulos + usuarios/sucursales extra, mensual o
   anual, precio de `/api/public/...plans` y cotización del backend), `/registro` (formulario del punto A2, con verificación de slug en vivo
   y vista previa de la dirección `vet-app.gaedet.com/<slug>`; al terminar, pantalla de éxito con el enlace de ingreso), `/contacto`
   (correo y WhatsApp como datos configurables por variables de entorno; sin backend de mensajes por ahora), `/terminos` y `/privacidad`
   (textos base razonables, marcados para revisión legal).
3. Encabezado con «Ingresar» (lleva a la app: `NEXT_PUBLIC_APP_URL`, en local `http://localhost:3100`) y «Prueba gratis 14 días»
   (→ `/registro`). Pie con enlaces legales.
4. La API se llama en el mismo host (`/api`, ADR 0002). En desarrollo: `next.config` con `rewrites` de `/api/:path*` a
   `http://localhost:8085/api/:path*` (configurable por `API_PROXY_URL`). Puerto de desarrollo 3101. `Dockerfile` (standalone) como el del
   hotel. SEO básico: metadata por página, `robots.txt`, `sitemap.xml`, Open Graph.
5. En la app de las clínicas, solo esto: la página raíz `veterinarysystemfront/src/app/page.tsx` debe tener un enlace «¿Aún no tienes
   cuenta? Prueba gratis» a la web pública (`NEXT_PUBLIC_PUBLIC_SITE_URL`, en local `http://localhost:3101/registro`).
6. Verificar: `npm run build` y `npm run lint` sin errores en `vet-public/`; levantar `npm run dev` en 3101 y comprobar con curl que cada
   página responde 200 y que el registro de punta a punta crea la clínica (y luego borrarla).

## Al terminar
- Marcar las fases 3 y 5 como hechas en el plan y escribir `docs/handoff/fase-3-5-resultado.md` (archivos, endpoints, páginas, pruebas,
  pendientes). Dejar el servidor de desarrollo de `vet-public` APAGADO al terminar.
