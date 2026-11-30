# Encargo: Fase 2 (precios modulares y suscripciones) del backend de la veterinaria

Leer antes de empezar:
- `docs/plan-superadmin-y-web-publica.md` (esta es la fila 2), `docs/handoff/fase-1-resultado.md` (lo que ya existe),
  `docs/adr/0001-multiempresa-por-schema.md` y `docs/adr/0002-urls-por-producto-y-empresa.md`.
- Referencia funcional, SOLO LECTURA (no modificar nada fuera de este repositorio):
  - `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/specs/modulo_15_precios_modulares.md`
  - `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/specs/modulo_14_superadmin.md` §3 y §4
  - `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/backend/src/HotelSaas/Modules/Billing/`,
    `.../Modules/Plans/` y `.../Shared/Authorization/` (FeatureGateMap, FeatureKeys)

## Reglas (las mismas de la fase 1)
- .NET 10, `backend/src/VetSaas`. Todo lo de esta fase vive en el schema `platform` (`PlatformDbContext`); prohibidas las columnas
  `tenant_id` en tablas de negocio. Las tablas de plataforma sí referencian a la empresa con `tenant_id` hacia `platform.tenants`,
  igual que `platform_audit_logs`.
- Convenciones de la veterinaria: rutas `/api/platform/*` (superadmin), `/api/public/*` (anónimo), `/api/subscriptions/*` y `/api/plans/*`
  (clínica con sesión); JSON plano; errores con `CodedException` + `ErrorCodes` (`plan_limit`, `feature_not_enabled`, `quota_exceeded`).
  Comentarios en español. Todo cambio del superadmin se audita con `IPlatformAuditService`.
- No tocar el frontend, no hacer commits, no revertir cambios ajenos sin commit.

## Por hacer
1. **Modelo** (portar del hotel, adaptado): `plans` (plan base: precio mensual, incluidos `max_users`, `max_branches`; −1 = ilimitado;
   `yearly_months`, `bundle_min_addons`, `bundle_discount_percent`, orden, activo), `addons` (categoría capacity/feature; `pricing_model`
   Flat, PerUnit, Graduated, Levels; `tiers` jsonb; `unit_size`, `max_quantity`, `quota_metric`, activo), `tenant_addons`
   (`quantity`, `pending_quantity`), `usage_counters` (por empresa, métrica y mes UTC `AAAA-MM`, incremento atómico con
   `INSERT … ON CONFLICT`), `subscriptions` (historial; a lo sumo una ACTIVE por empresa con índice único parcial; precio y `items` jsonb
   congelados; ciclo mensual/anual; período; cancelada al fin del período) y `subscription_payments` (simulados; solo últimos 4 de la
   tarjeta; número `GAE-VET-AAAA-NNNNNN` con secuencia; estado; reembolso).
2. **Catálogo inicial** (seeder idempotente, solo crea lo que falta; luego se edita en el panel). Precios iniciales en soles:
   - Plan base «Clínica»: S/ 79 al mes, incluye 3 usuarios y 1 sucursal; anual = 10 meses; 3 o más módulos → 10 % de descuento.
   - Capacidad: usuarios (S/ 15 cada bloque de 5), sucursales (S/ 39 cada una).
   - Funcionalidad (clave del módulo entre paréntesis): veterinaria de campo (`fieldwork`) S/ 39; peluquería (`grooming`) S/ 19;
     hospitalización y quirófano (`hospitalization`) S/ 29; laboratorio (`laboratory`) S/ 19; reportes avanzados (`advanced_reports`) S/ 29;
     citas en línea del portal público (`online_booking`) S/ 19.
3. **Entitlements** (`IEntitlementService`, caché 30 s, invalidable): módulos activos = módulos contratados; límites = incluido + capacidad.
   **Prueba gratis**: todos los módulos y límites holgados (`Billing:Trial:users` = 20, `Billing:Trial:branches` = 3).
4. **Dónde se aplica**:
   - Módulos por ruta (403 `feature_not_enabled`), en un mapa único tipo `FeatureGateMap`: `/api/fieldwork/**`, `/api/farms/**` y
     `/api/geo-zones/**` → `fieldwork`; `/api/grooming-sessions/**` → `grooming`; `/api/hospitalizations/**`, `/api/cages/**` y
     `/api/surgical-reports/**` → `hospitalization`; `/api/laboratory-requests/**` y `/api/laboratory-tests/**` → `laboratory`;
     `/api/reports/**` → `advanced_reports`; `POST /api/public/appointments/**` → `online_booking`. Los GET de lo ya registrado siguen
     permitidos salvo en reportes, como en el hotel. Verificar las rutas reales en `Shared/Infrastructure/Security/AccessRules.cs` y en
     los endpoints, y que la API no arranque si una regla no cubre ninguna ruta.
   - Capacidad: crear usuario y crear sucursal → 403 `plan_limit` al superar el límite; lo existente nunca se bloquea.
5. **API de la clínica** (solo `ROLE_ADMIN` para escribir): `GET /api/plans` (plan base y catálogo), `POST /api/plans/quote`
   (`{cycle, addons:[{code, quantity}]}`), `GET /api/subscriptions/current` (estado, módulos, límites, uso, suscripción, cotización de
   renovación), `GET /api/subscriptions/payments`, `POST /api/subscriptions/checkout | addons | cancel | resume`. Pagos simulados:
   `4242424242424242` aprueba, `4000000000000002` rechaza, `4000000000009995` rechaza por fondos, otra con Luhn válido aprueba; nunca guardar
   la tarjeta completa. Flag `Billing:SimulatedPayments` (true por omisión; false → 501). Subir módulos a mitad de período = cobro
   prorrateado y aplica ya; bajar = al fin del período.
   **Importante:** estas rutas ya están permitidas para una clínica vencida en `TenantMiddleware` (`LockedAllowed`); comprobarlo.
6. **Job de facturación** (`BackgroundService` cada 6 h; `Billing:JobEnabled`, `Billing:GraceDays` = 3): prueba vencida → EXPIRED;
   período terminado y cancelada → CANCELLED; sin pago pasada la gracia → EXPIRED; aplica las bajas programadas. Invalida el registro de
   empresas y los entitlements.
7. **API del superadmin**: `GET/POST/PUT /api/platform/plans` y `/api/platform/addons` (escribir: OWNER);
   `GET /api/platform/tenants/{id}/subscriptions`, `GET /api/platform/tenants/{id}/entitlements`,
   `PUT /api/platform/tenants/{id}/addons` (manual, sin cobro, OWNER, auditado), `POST /api/platform/tenants/{id}/activate`
   (pago manual o activación, OWNER), `GET /api/platform/payments` (filtros y paginado), `POST /api/platform/payments/{id}/refund` (OWNER),
   `POST /api/platform/billing/run-job` (OWNER). Agregar MRR y conteo por plan al `GET /api/platform/dashboard` y la última ejecución del
   job a `GET /api/platform/system`.
8. Migración EF `PlatformBilling` del contexto de plataforma. Registrar los servicios.
9. Pruebas: si existe `backend/src/VetSaas.Tests` con proyecto, agregar pruebas de precios (normalización, prorrateo, descuento por
   paquete, anual) al estilo de `HotelSaas.Tests/PricingTests.cs`; si no existe, crear el proyecto xUnit mínimo y agregarlo a `VetSaas.sln`.

## Cómo compilar y probar
- API en el contenedor `vet_api_dev` (`dotnet watch`, puerto 8085, SDK 10); PostgreSQL `vet_pg_dev` (puerto 5544, vet/vet, BD `vet_dev`).
  Errores: `docker logs --since 2m vet_api_dev 2>&1 | grep "error CS"`. Migraciones como en la fase 1.
- Credenciales: superadmin `super@vet.local` / `superadmin-dev-1234`; clínica `coryvet`, `admin` / `admin1234`. Para probar los límites,
  los módulos y el vencimiento, crear una clínica de prueba propia desde el panel y borrarla al final (no dejar `coryvet` ni `patitas`
  vencidas, suspendidas ni sin módulos).
- Probar con curl: prueba gratis con todo habilitado; checkout aprobado y rechazado; módulo no contratado → 403 `feature_not_enabled`;
  límite de usuarios → 403 `plan_limit`; alta prorrateada; baja programada; cancelación y reanudación; job (vencer una prueba);
  activación manual y reembolso desde el panel.

## Al terminar
- Marcar la fase 2 como hecha en el plan y escribir `docs/handoff/fase-2-resultado.md` (archivos, endpoints con ejemplos, resultado de
  cada prueba, pendientes o dudas).
