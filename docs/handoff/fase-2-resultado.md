# Resultado de la Fase 2 — Precios modulares y suscripciones

Fase completada, compilada sin errores en `vet_api_dev` (.NET 10), migrada sobre `vet_dev` (`PlatformBilling`), cubierta con 30 pruebas unitarias en `VetSaas.Tests` (30/30 en verde) y verificada de extremo a extremo con `curl`.

---

## 1. Archivos tocados

### Creados
- `backend/src/VetSaas/Modules/Billing/Domain/BillingEntities.cs` — Enums (`AddonPricingModel`, `BillingCycle`, `SubscriptionStatus`, `PaymentStatus`) y entidades del schema `platform`: `Plan`, `Addon`, `AddonTier`, `TenantAddon`, `UsageCounter`, `Subscription`, `SubscriptionItem` y `SubscriptionPayment`.
- `backend/src/VetSaas/Modules/Billing/Application/Pricing.cs` — `FeatureKeys`, `CapacityResources`, `UsageMetrics` y `PricingCalculator` (normalización de selección, modelos `Flat`/`PerUnit`/`Graduated`/`Levels`, descuento por paquete, ciclo anual y prorrateo).
- `backend/src/VetSaas/Modules/Billing/Application/BillingDtos.cs` — DTOs de planes, módulos, cotización, suscripción actual, pagos, activación manual y resultado del job.
- `backend/src/VetSaas/Modules/Billing/Application/PlanAndAddonServices.cs` — `IPlanService`/`PlanService` e `IAddonService`/`AddonService` (catálogo público y administración con validación, auditoría e invalidación de caché).
- `backend/src/VetSaas/Modules/Billing/Application/EntitlementAndLimitServices.cs` — `IEntitlementService`/`EntitlementService` (caché de 30 s, reglas de prueba gratis con `Billing:Trial:*`, incremento atómico de `usage_counters` con `INSERT … ON CONFLICT`, control `403 quota_exceeded`) e `IPlanLimitService`/`PlanLimitService` (`403 plan_limit` en alta de usuario/sucursal y resumen comercial `GetTenantSubscriptionAsync`).
- `backend/src/VetSaas/Modules/Billing/Application/SubscriptionBillingService.cs` — `ISubscriptionBillingService`/`SubscriptionBillingService` (checkout simulado con Luhn y tarjetas de prueba, correlativo `GAE-VET-AAAA-NNNNNN` con secuencia PostgreSQL, cambios de módulos a mitad de período con prorrateo en altas y `pending_quantity` en bajas, cancelación/reanudación, activación manual y reembolsos) e `IAdminSubscriptionService`/`AdminSubscriptionService`.
- `backend/src/VetSaas/Modules/Billing/Application/BillingJobService.cs` — `BillingJobState`, `IBillingJobService`/`BillingJobService` y `BillingBackgroundService` (cada 6 h, configurable con `Billing:JobEnabled` y `Billing:GraceDays = 3`).
- `backend/src/VetSaas/Modules/Billing/Infrastructure/PlanSeeder.cs` — Seeder idempotente del plan base «Clínica» (S/ 79, 3 usuarios, 1 sucursal, anual = 10 meses, ≥ 3 módulos → 10 % descuento) y los 8 módulos iniciales (`extra_users`, `extra_branches`, `fieldwork`, `grooming`, `hospitalization`, `laboratory`, `advanced_reports`, `online_booking`), más backfill inicial de módulos a clínicas `ACTIVE` preexistentes sin suscripción (`coryvet` y `patitas`).
- `backend/src/VetSaas/Modules/Billing/Endpoints/BillingEndpoints.cs` — Endpoints de clínica `/api/plans/*` y `/api/subscriptions/*`.
- `backend/src/VetSaas/Shared/Infrastructure/Security/FeatureGateMap.cs` — Mapa único `FeatureGateMap`, middleware `FeatureGateMiddleware` (`403 feature_not_enabled`, manteniendo GET permitido salvo en reportes avanzados y `POST /api/public/appointments/**`) y verificación al arranque `FeatureGateGuard.Verify(...)`.
- `backend/src/VetSaas/Shared/Infrastructure/Persistence/Migrations/Platform/20261130001751_PlatformBilling.cs` y `.Designer.cs` — Migración EF `PlatformBilling` de `PlatformDbContext` (secuencia `platform.invoice_number_seq`, tablas `plans`, `addons`, `tenant_addons`, `usage_counters`, `subscriptions` con índice único parcial `ux_subscriptions_active_tenant`, `subscription_payments` y columnas `plan_code` / `renews_at` en `tenants`).
- `backend/src/VetSaas.Tests/VetSaas.Tests.csproj` y `backend/src/VetSaas.Tests/PricingTests.cs` — Proyecto xUnit mínimo agregado a `VetSaas.sln` con 30 pruebas unitarias.

### Modificados
- `backend/src/VetSaas/Modules/Platform/Domain/PlatformEntities.cs` — Agregadas columnas `PlanCode` (default `"clinica"`) y `RenewsAt` en `Tenant`.
- `backend/src/VetSaas/Shared/Infrastructure/Persistence/PlatformDbContext.cs` — Registrados `DbSet`s de facturación, secuencia `invoice_number_seq`, conversiones `jsonb` (`features`, `tiers`, `items`) e índice único parcial `ux_subscriptions_active_tenant` (`status = 'ACTIVE'`).
- `backend/src/VetSaas/Shared/Infrastructure/Tenancy/TenantProvisioner.cs` — Asigna automáticamente el código del plan base activo al provisionar nuevas clínicas.
- `backend/src/VetSaas/Modules/Users/Application/UserServices.cs` — Control de límite de usuarios activos (`403 plan_limit`) en `RegisterUserAsync`.
- `backend/src/VetSaas/Modules/Branches/Application/BranchServices.cs` y `backend/src/VetSaas/Modules/Employees/Endpoints/EmployeeEndpoints.cs` — Agregado `CreateAsync` / `POST /api/branches` (`ROLE_ADMIN`) con control de límite de sucursales (`403 plan_limit`).
- `backend/src/VetSaas/Modules/Platform/PlatformModule.cs` — Invocación de `PlanSeeder.SeedAsync` en `BootstrapAsync` y mapeo de todos los endpoints de facturación del superadmin (`/api/platform/plans`, `/addons`, `/tenants/{id}/subscriptions|entitlements|addons|activate`, `/payments`, `/payments/{id}/refund`, `/billing/run-job`).
- `backend/src/VetSaas/Modules/Platform/Application/PlatformTenantService.cs` — Agregados `mrr`, `mrrCurrency` y `byPlan` a `GET /api/platform/dashboard`; `ReactivateAsync` ahora verifica primero suscripción `ACTIVE` vigente e invalida entitlements en cambios de estado.
- `backend/src/VetSaas/Modules/Platform/Application/PlatformSystemService.cs` — Agregados `billingJobLastRunAt`, `billingJobLastResult`, `billingJobEnabled` y `simulatedPaymentsEnabled` a `GET /api/platform/system`.
- `backend/src/VetSaas/ModuleRegistration.cs` y `backend/src/VetSaas/Program.cs` — Registro de servicios, `BillingBackgroundService`, `FeatureGateMiddleware` y `FeatureGateGuard.Verify(...)` al arrancar.
- `backend/src/VetSaas/appsettings.json` — Sección `Billing` con defaults explícitos (`SimulatedPayments`, `JobEnabled`, `GraceDays`, `TrialDays`, `Trial:users`, `Trial:branches`).
- `backend/VetSaas.sln` — Agregado el proyecto `src/VetSaas.Tests/VetSaas.Tests.csproj`.
- `docs/plan-superadmin-y-web-publica.md` — Fase 2 marcada como `hecho`.

---

## 2. Endpoints implementados (ejemplos)

> Todas las respuestas son JSON plano sin sobre. Errores en formato `{"error", "message", "code"}`.

### Clínica autenticada (`/api/plans` y `/api/subscriptions` — permitidos en clínicas vencidas vía `TenantMiddleware.LockedAllowed`)

#### `GET /api/plans` · `GET /api/plans/addons`
- Devuelve el plan base activo, la lista de planes activos y el catálogo de módulos activos:
  ```json
  {
    "plan": { "code": "clinica", "name": "Clínica", "monthlyPrice": 79.00, "currency": "PEN", "maxUsers": 3, "maxBranches": 1, "yearlyMonths": 10, "bundleMinAddons": 3, "bundleDiscountPercent": 10.00, "isActive": true },
    "plans": [ "..." ],
    "addons": [ "..." ]
  }
  ```

#### `POST /api/plans/quote`
- Request:
  ```json
  { "cycle": "Yearly", "addons": [{ "code": "fieldwork", "quantity": 1 }, { "code": "grooming", "quantity": 1 }, { "code": "laboratory", "quantity": 1 }, { "code": "extra_users", "quantity": 7 }] }
  ```
- Response `200 OK`:
  ```json
  {
    "planCode": "clinica",
    "planName": "Clínica",
    "currency": "PEN",
    "cycle": "Yearly",
    "lines": [
      { "code": "clinica", "name": "Plan Clínica", "category": "base", "quantity": 1, "unitLabel": "", "monthly": 79.00 },
      { "code": "extra_users", "name": "Usuarios adicionales", "category": "capacity", "quantity": 10, "unitLabel": "usuarios", "monthly": 30.00 },
      { "code": "fieldwork", "name": "Veterinaria de campo", "category": "feature", "quantity": 1, "unitLabel": "", "monthly": 39.00 },
      { "code": "grooming", "name": "Peluquería", "category": "feature", "quantity": 1, "unitLabel": "", "monthly": 19.00 },
      { "code": "laboratory", "name": "Laboratorio", "category": "feature", "quantity": 1, "unitLabel": "", "monthly": 19.00 }
    ],
    "subtotal": 186.00,
    "bundleDiscount": 7.70,
    "monthly": 178.30,
    "periodMonths": 10,
    "periodTotal": 1783.00
  }
  ```

#### `GET /api/subscriptions/current`
- Response `200 OK`:
  ```json
  {
    "status": "TRIAL",
    "planCode": "clinica",
    "planName": "Clínica",
    "trialEndsAt": "2026-12-14T00:23:35.960684",
    "renewsAt": null,
    "isTrial": true,
    "features": ["advanced_reports", "fieldwork", "grooming", "hospitalization", "laboratory", "online_booking"],
    "addons": [],
    "users": { "used": 1, "limit": 20 },
    "branches": { "used": 1, "limit": 3 },
    "quotas": [],
    "subscription": null,
    "renewalQuote": { "planCode": "clinica", "monthly": 79.00, "periodTotal": 79.00 }
  }
  ```

#### `POST /api/subscriptions/checkout` (solo `ROLE_ADMIN`)
- Request:
  ```json
  { "cycle": "Monthly", "cardNumber": "4242424242424242", "addons": [{ "code": "grooming", "quantity": 1 }] }
  ```
- Response `200 OK`:
  ```json
  {
    "id": "7f8d657a-f7b9-452d-90ab-0c8a1fd45976",
    "tenantId": "dd320db1-ddcb-458c-8e2a-5f823c60a872",
    "tenantName": "Clinica Probe",
    "kind": "subscription",
    "planCode": "clinica",
    "cycle": "Monthly",
    "amount": 98.00,
    "currency": "PEN",
    "status": "PAID",
    "method": "simulated_card",
    "cardLast4": "4242",
    "reference": "SIM-1D5DD8D35E",
    "invoiceNumber": "GAE-VET-2026-000001",
    "description": "Plan Clínica + 1 módulo · mensual"
  }
  ```

#### `POST /api/subscriptions/addons` (solo `ROLE_ADMIN`)
- Alta prorrateada (con `cardNumber`): cobra el delta proporcional a los días restantes y aplica inmediatamente.
- Baja programada (sin tarjeta, `chargedNow: 0`): guarda `pendingQuantity` (0 si se quita) hasta el fin del período.

#### `POST /api/subscriptions/cancel` · `POST /api/subscriptions/resume` · `GET /api/subscriptions/payments` (solo `ROLE_ADMIN`)
- Cancelación/reanudación de renovación al fin del período y listado de últimos 100 pagos de la clínica.

#### `POST /api/branches` (solo `ROLE_ADMIN`)
- Crea una sucursal respetando el límite de capacidad (`403 plan_limit` si se alcanza el tope).

### Superadmin (`/api/platform/*`)
- `GET /api/platform/plans` (OWNER/SUPPORT) · `POST /api/platform/plans` (OWNER) · `PUT /api/platform/plans/{id}` (OWNER)
- `GET /api/platform/addons` (OWNER/SUPPORT) · `POST /api/platform/addons` (OWNER) · `PUT /api/platform/addons/{id}` (OWNER)
- `GET /api/platform/tenants/{id}/subscriptions` (OWNER/SUPPORT)
- `GET /api/platform/tenants/{id}/entitlements` (OWNER/SUPPORT)
- `PUT /api/platform/tenants/{id}/addons` (OWNER, sin cobro, auditado)
- `POST /api/platform/tenants/{id}/activate` (OWNER, pago manual/activación con comprobante `GAE-VET-AAAA-NNNNNN`, auditado)
- `GET /api/platform/payments?search=&status=&tenantId=&page=1&pageSize=25` (OWNER/SUPPORT)
- `POST /api/platform/payments/{id}/refund` (OWNER, marca `REFUNDED` sin revertir suscripción, auditado)
- `POST /api/platform/billing/run-job` (OWNER, auditado):
  ```json
  { "trialsExpired": 1, "subscriptionsCancelled": 1, "subscriptionsLapsed": 0, "addonsApplied": 1 }
  ```
- `GET /api/platform/dashboard` — ahora incluye `mrr`, `mrrCurrency` (`"PEN"`) y `byPlan` (`{"clinica": N}`).
- `GET /api/platform/system` — ahora incluye `billingJobLastRunAt`, `billingJobLastResult`, `billingJobEnabled` y `simulatedPaymentsEnabled`.

---

## 3. Resultados de pruebas

### Pruebas unitarias (`dotnet test src/VetSaas.Tests/VetSaas.Tests.csproj`)
- **30/30 PASS** (`PricingTests.cs`): plan base, normalización `PerUnit`/`Flat`, tramos `Graduated`, niveles `Levels`, descuento por paquete (3+ módulos 10 % solo sobre funcionalidad; 2 módulos 0 %), ciclo anual (`yearly_months = 10`), módulos retirados (rechazo y conservación al renovar), prorrateo (mitad de período, inicio, baja = 0, vencido = 0), `EntitlementService.Compute` (contratado y prueba gratis), `FeatureGateMap` (todas las rutas, GET permitidos salvo reportes, `POST /api/public/appointments/**`, rutas base no bloqueadas) y validación Luhn/tarjetas de prueba.

### Pruebas end-to-end con `curl` (sobre clínica temporal `billing-probe` y `trial-probe`, eliminadas al cierre)

| Prueba | Resultado | Detalle observado |
|---|---|---|
| Compilación en `vet_api_dev` y arranque con `FeatureGateGuard.Verify` | PASS | `0 Error(s)`, todas las reglas de `FeatureGateMap` cubren endpoints reales. |
| Migración `PlatformBilling` y `PlanSeeder` | PASS | Plan «Clínica» (S/ 79) + 8 módulos creados; `coryvet` y `patitas` conservan 6/6 módulos. |
| Prueba gratis con todo habilitado | PASS | `GET /api/subscriptions/current` devolvió `isTrial: true`, 6 módulos y límites `users: 20`, `branches: 3`; `POST /api/geo-zones` y `POST /api/reports/graphql` devolvieron `200`. |
| Cotización (`POST /api/plans/quote`) | PASS | `extra_users: 7` → `10` (S/ 30), 3 módulos → 10 % descuento (`7.70`), anual × 10 = `1783.00`. |
| Checkout rechazado (`4000000000000002` y `4000000000009995`) | PASS | `409`; registrados pagos `FAILED` con `cardLast4` (`0002`, `9995`) y `failureReason` (`card_declined`, `insufficient_funds`). |
| Checkout aprobado (`4242424242424242`) | PASS | `200`, pago `PAID` por S/ 98.00 con `invoiceNumber: "GAE-VET-2026-000001"` y `cardLast4: "4242"`. |
| Módulo no contratado → `403 feature_not_enabled` | PASS | `POST /api/geo-zones`, `POST /api/reports/graphql` y `POST /api/public/appointments/request` devolvieron `403 code: "feature_not_enabled"`. |
| GET permitido en módulos con datos existentes | PASS | `GET /api/geo-zones` y `GET /api/public/company` devolvieron `200`. |
| Límite de sucursales y usuarios → `403 plan_limit` | PASS | Crear 2.ª sucursal (`POST /api/branches`) y 4.º usuario (`POST /api/admin/register`) devolvieron `403 code: "plan_limit"`. |
| Restricción `ROLE_ADMIN` en facturación | PASS | Usuario `ROLE_RECEPTIONIST` intentando `POST /api/subscriptions/cancel` recibió `403`. |
| Alta prorrateada (`POST /api/subscriptions/addons`) | PASS | Cobró S/ 93.00 (`GAE-VET-2026-000002`) y desbloqueó de inmediato `POST /api/geo-zones` (`200`), 2.ª sucursal (`201`) y 4.º usuario (`200`). |
| Baja programada (`POST /api/subscriptions/addons`) | PASS | Sin tarjeta, `chargedNow: 0`, `fieldwork` quedó con `quantity: 1, pendingQuantity: 0` y siguió operativo; intentar bajar `extra_branches` por debajo del uso actual (`2`) devolvió `409`. |
| Cancelación y reanudación | PASS | `POST /api/subscriptions/cancel` marcó `cancelAtPeriodEnd: true`; `POST /api/subscriptions/resume` lo volvió a `false`. |
| Job: vencer prueba, aplicar baja programada y cancelación | PASS | `POST /api/platform/billing/run-job` devolvió `trialsExpired: 1, subscriptionsCancelled: 1, addonsApplied: 1`; clínica vencida accedió a `/api/plans` y `/api/subscriptions/current` (`200`) y recibió `403 company_expired` en `/api/customers/list`; `fieldwork` se eliminó al cerrar el período. |
| Job: impago pasada la gracia (3 días) | PASS | `subscriptionsLapsed: 1` y estado de la clínica pasó a `EXPIRED`. |
| Activación manual, módulos manuales y reembolso | PASS | `POST /tenants/{id}/activate` generó `GAE-VET-2026-000003`; `PUT /tenants/{id}/addons` recalculó suscripción a S/ 184.30 (con descuento de paquete); `POST /payments/{id}/refund` marcó `REFUNDED` sin revertir la suscripción. |
| CRUD de planes/módulos, política `OWNER` vs `SUPPORT`, dashboard, sistema y auditoría | PASS | `SUPPORT` lee catálogo (`200`) y recibe `403 platform_owner_only` al escribir o correr el job; `dashboard` expone `mrr` y `byPlan`; `system` expone última ejecución del job; todas las acciones aparecen en `platform_audit_logs`. |
| Limpieza e integridad de `coryvet` y `patitas` | PASS | Eliminados `billing-probe`, `trial-probe`, schemas `t_billing_probe`/`t_trial_probe` y datos temporales; `coryvet` y `patitas` quedan `ACTIVE` con 6/6 módulos. |

---

## 4. Notas técnicas y pendientes

- **Rutas públicas de planes (Fase 3)**: en esta fase los endpoints `/api/plans` y `/api/plans/quote` son para clínicas autenticadas (como pide el encargo). En Fase 3 se expondrán las rutas anónimas `/api/public/plans`, `/api/public/plans/quote` y `/api/public/signup` reutilizando `IPlanService` y `IAddonService` ya implementados.
- **Módulos con cupo (`usage_counters` / `Levels`)**: la tabla `platform.usage_counters`, el incremento atómico `INSERT … ON CONFLICT` y `IEntitlementService.AssertQuotaAsync` (`403 quota_exceeded`) ya están implementados y listos; actualmente ninguno de los 8 módulos iniciales usa `Levels`, pero al crear un módulo por niveles desde el panel funcionará sin cambios de esquema.
- **Propiedad de archivos de migración**: igual que en Fase 1, `20261130001751_PlatformBilling*.cs` se generó dentro de `vet_api_dev` con propietario `root:root` y permisos `644`.
