# Resultado de la Fase 1 — Base de plataforma (superadmin)

Fase completada, compilada sin errores en `vet_api_dev` (.NET 10), migrada sobre `vet_dev` y verificada de extremo a extremo con `curl`.

---

## 1. Archivos tocados

### Creados
- `backend/src/VetSaas/Modules/Platform/Application/PlatformTeamService.cs` — Servicio de equipo (`OWNER` only) y «mi cuenta» + 2FA TOTP (`IPlatformTeamService`, `PlatformTeamService` y sus DTOs).
- `backend/src/VetSaas/Modules/Platform/Application/PlatformTenantService.cs` — Servicio de empresas multi-schema (listado paginado con conteos por schema, detalle con usuarios/sucursales, alta, edición, suspensión, reactivación, extensión de prueba, cierre de sesiones, habilitar/deshabilitar usuario de clínica, impersonación y dashboard).
- `backend/src/VetSaas/Modules/Platform/Application/PlatformSystemService.cs` — Servicio de estado del sistema (versión, entorno, hora, uptime del proceso, conectividad y latencia de BD, migraciones de plataforma y estado de migraciones por schema de empresa).
- `backend/src/VetSaas/Shared/Infrastructure/Persistence/Migrations/Platform/20261129233700_PlatformPhase1.cs` y `.Designer.cs` — Migración EF `PlatformPhase1` de `PlatformDbContext`.

### Modificados
- `backend/src/VetSaas/Shared/Infrastructure/Security/AttemptLimiter.cs` — Agregado `Reset(string key)`.
- `backend/src/VetSaas/Modules/Users/Endpoints/UserEndpoints.cs` — Llamada a `limiter.Reset(userKey)` tras login exitoso de clínica.
- `backend/src/VetSaas/Shared/Infrastructure/Security/JwtService.cs` — `CreatePlatformToken(Guid adminId, string email, PlatformRole role)` con claim `platform_role`; agregado `CreateImpersonationToken(...)` con claim `impersonated_by` y vigencia fija de 30 minutos.
- `backend/src/VetSaas/Modules/Platform/Application/PlatformSecurity.cs` — Agregado `PlatformTime` (UTC con `DateTimeKind.Unspecified` compatible con columnas `timestamp without time zone` en Npgsql 10), sobrecarga `IPlatformAuditService.LogAsAsync(...)` para auditar el login antes de emitir JWT, filtro `ILike` por actor y `PlatformAuthorizationResultHandler` para devolver JSON con código estable `platform_owner_only` / `not_superadmin` en rechazos 403.
- `backend/src/VetSaas/Shared/Infrastructure/Tenancy/TenantProvisioner.cs` — Ajuste de `TrialEndsAt` con `DateTimeKind.Unspecified` para escritura segura en PostgreSQL (`timestamp without time zone`).
- `backend/src/VetSaas/Program.cs` — Política `PlatformOwner` (`is_superadmin=true` + `platform_role=OWNER`) y registro de `IAuthorizationMiddlewareResultHandler` (`PlatformAuthorizationResultHandler`).
- `backend/src/VetSaas/Modules/Platform/PlatformModule.cs` — Login de superadmin (límite 5/correo y 30/IP en 15 min, reset en éxito, verificación 2FA TOTP con `401 two_factor_required`, actualización de `LastLoginAt` y auditoría), filtro de sesión en todo `/api/platform` (rechaza inactivos o `nbf < SessionsRevokedAt` con `401 session_revoked`) y mapeo completo de rutas `/api/platform/*` (quitando los antiguos `/{id}/suspend` sin motivo y `/{id}/activate`).
- `backend/src/VetSaas/ModuleRegistration.cs` — Registro de `TotpService`, `IPlatformActor`, `IPlatformAuditService`, `IPlatformTeamService`, `IPlatformTenantService` e `IPlatformSystemService`.
- `backend/src/VetSaas/Shared/Infrastructure/Persistence/Migrations/Platform/PlatformDbContextModelSnapshot.cs` — Actualizado por la migración `PlatformPhase1`.
- `docs/plan-superadmin-y-web-publica.md` — Fase 1 marcada como `hecho`.

---

## 2. Endpoints implementados (ejemplos de request / response)

> Todas las respuestas son JSON plano (sin sobre `{success, data}`). Los errores siguen `{"error", "message", "code"}`.
> Salvo `POST /api/platform/auth/login`, todos requieren `Authorization: Bearer <token-superadmin>` y pasan por el filtro de sesión activa/revocada.

### Autenticación

#### `POST /api/platform/auth/login` (público)
- Request:
  ```json
  { "email": "super@vet.local", "password": "superadmin-dev-1234", "code": "123456" }
  ```
  (`code` opcional; requerido si la cuenta tiene 2FA activo.)
- Response `200 OK`:
  ```json
  {
    "token": "<jwt-con-claim-platform_role>",
    "name": "Superadmin",
    "email": "super@vet.local",
    "role": "OWNER",
    "totpEnabled": false
  }
  ```
- Si 2FA está activo y falta `code` → `401 Unauthorized`:
  ```json
  { "error": "No autorizado", "message": "Ingresa el código de verificación en dos pasos", "code": "two_factor_required" }
  ```

### Mi cuenta y 2FA (OWNER o SUPPORT)

#### `GET /api/platform/me`
- Response `200 OK`:
  ```json
  {
    "id": "dcddc8d2-ce75-421c-be80-c83644947481",
    "name": "Superadmin",
    "email": "super@vet.local",
    "role": "OWNER",
    "totpEnabled": false,
    "lastLoginAt": "2026-11-29T23:42:09.728299"
  }
  ```

#### `POST /api/platform/me/2fa/setup`
- Response `200 OK`:
  ```json
  {
    "secret": "O4FJVGCBN3ABD6DDPR26VUHYZTONLR47",
    "otpAuthUri": "otpauth://totp/Gaedet%20Vet%20Admin:super%40vet.local?secret=O4FJVGCBN3ABD6DDPR26VUHYZTONLR47&issuer=Gaedet%20Vet%20Admin&digits=6&period=30"
  }
  ```

#### `POST /api/platform/me/2fa/enable` · `POST /api/platform/me/2fa/disable`
- Request: `{ "code": "482910" }`
- Response `200 OK`: `{ "message": "2FA activado" }` / `{ "message": "2FA desactivado" }`

### Equipo de plataforma (solo OWNER — `SUPPORT` recibe `403 platform_owner_only`)

#### `GET /api/platform/team`
- Response `200 OK`:
  ```json
  [
    {
      "id": "dcddc8d2-ce75-421c-be80-c83644947481",
      "name": "Superadmin",
      "email": "super@vet.local",
      "role": "OWNER",
      "isEnabled": true,
      "totpEnabled": false,
      "lastLoginAt": "2026-11-29T23:42:11.123222",
      "createdAt": "2026-11-16T21:10:19.422136"
    }
  ]
  ```

#### `POST /api/platform/team`
- Request:
  ```json
  { "name": "Ana Soporte", "email": "soporte@vet.local", "password": "Soporte2026!", "role": "SUPPORT" }
  ```
- Response `201 Created`: objeto `TeamMemberResponse`.

#### `PUT /api/platform/team/{id}`
- Request: `{ "name": "Ana Soporte Editada", "role": "SUPPORT", "isEnabled": true }`
- Response `200 OK`: objeto `TeamMemberResponse`.

#### `POST /api/platform/team/{id}/reset-password`
- Request: `{ "newPassword": "Soporte2027!" }`
- Response `200 OK`: `{ "message": "Contraseña restablecida y sesiones cerradas" }`

#### `DELETE /api/platform/team/{id}/2fa`
- Response `200 OK`: `{ "message": "2FA desactivado" }`

### Empresas (`/api/platform/tenants`)

#### `GET /api/platform/tenants?search=&status=&sort=&page=1&pageSize=20`
- Response `200 OK`:
  ```json
  {
    "items": [
      {
        "id": "bb50a3d8-3254-454e-8f03-943271cb226f",
        "slug": "coryvet",
        "name": "Veterinaria coryvet",
        "schema": "t_coryvet",
        "status": "ACTIVE",
        "storedStatus": "ACTIVE",
        "trialEndsAt": null,
        "ruc": null,
        "contactEmail": null,
        "contactPhone": null,
        "usersCount": 1,
        "branchesCount": 1,
        "customersCount": 1,
        "patientsCount": 2,
        "createdAt": "2026-11-16T21:10:36.864419"
      }
    ],
    "total": 1,
    "page": 1,
    "pageSize": 20
  }
  ```

#### `GET /api/platform/tenants/{id}`
- Response `200 OK`: detalle con `status` (efectivo), `storedStatus`, `trialEndsAt`, `ruc`, `contactEmail`, `contactPhone`, `internalNotes`, `suspensionReason`, `suspendedAt`, `sessionsRevokedAt`, `createdAt`, conteos (`usersCount`, `branchesCount`, `customersCount`, `patientsCount`), `users` (`id`, `username`, `employeeName`, `email`, `roles`, `isActive`) y `branches` (`id`, `name`, `location`).

#### `POST /api/platform/tenants`
- Request:
  ```json
  {
    "slug": "clinica-prueba",
    "name": "Clinica Prueba",
    "adminUsername": "admin",
    "adminPassword": "TestAdmin1234!",
    "adminEmail": "admin@prueba.vet",
    "contactPhone": "999111222",
    "ruc": "20123456789"
  }
  ```
- Response `201 Created`: objeto `TenantDetailResponse` (arranca en `TRIAL` por `Billing:TrialDays`, 14 días por omisión, salvo `startActive: true`).

#### `PUT /api/platform/tenants/{id}`
- Request:
  ```json
  { "name": "Clinica Prueba Editada", "ruc": "20987654321", "contactEmail": "contacto@prueba.vet", "contactPhone": "988777666", "internalNotes": "Cliente piloto" }
  ```
- Response `200 OK`: objeto `TenantDetailResponse`.

#### `POST /api/platform/tenants/{id}/suspend` (solo OWNER)
- Request: `{ "reason": "Incumplimiento de pago" }`
- Response `200 OK`: objeto `TenantDetailResponse` con `status: "SUSPENDED"`.

#### `POST /api/platform/tenants/{id}/reactivate` (solo OWNER)
- Response `200 OK`: objeto `TenantDetailResponse` restaurado a su estado natural (`ACTIVE` si estaba activa, `TRIAL` si la prueba sigue vigente, `EXPIRED` si venció).

#### `POST /api/platform/tenants/{id}/extend-trial`
- Request: `{ "days": 7 }` (1..90)
- Response `200 OK`: objeto `TenantDetailResponse` en `TRIAL`.

#### `POST /api/platform/tenants/{id}/revoke-sessions`
- Response `200 OK`: `{ "message": "Sesiones de la empresa cerradas" }`

#### `PUT /api/platform/tenants/{id}/users/{userId}/enabled`
- Request: `{ "isEnabled": false }`
- Response `200 OK`: `{ "message": "Usuario deshabilitado" }` / `{ "message": "Usuario habilitado" }`

#### `POST /api/platform/tenants/{id}/impersonate`
- Request: `{ "reason": "Revisión de configuración" }`
- Response `200 OK`:
  ```json
  {
    "token": "<jwt-clinica-30min-con-impersonated_by>",
    "slug": "clinica-prueba",
    "url": "/clinica-prueba/dashboard"
  }
  ```

### Dashboard, Auditoría y Sistema

#### `GET /api/platform/dashboard`
- Response `200 OK`:
  ```json
  {
    "totalTenants": 3,
    "byStatus": { "PROVISIONING": 0, "TRIAL": 1, "ACTIVE": 2, "EXPIRED": 0, "SUSPENDED": 0, "CANCELLED": 0 },
    "newThisMonth": 3,
    "expiringTrials": [
      { "id": "...", "slug": "clinica-prueba", "name": "Clinica Prueba Editada", "contactEmail": "contacto@prueba.vet", "trialEndsAt": "2026-12-04T23:42:22.607968", "daysLeft": 5 }
    ],
    "signupsLast30Days": [ { "date": "2026-10-31", "count": 0 }, "..." ],
    "recentSignups": [ "..." ]
  }
  ```

#### `GET /api/platform/audit-log?tenantId=&action=&actor=&from=&to=&page=1&pageSize=25`
- Response `200 OK`:
  ```json
  {
    "items": [
      {
        "id": "36757644-3b21-48f7-aa27-ec7b7411c36a",
        "createdAt": "2026-11-29T23:42:22.698918",
        "actorEmail": "super@vet.local",
        "action": "tenant.reactivate",
        "targetType": "tenant",
        "targetId": "8f04bd54-20ac-42c8-bd18-2209f65aa753",
        "tenantId": "8f04bd54-20ac-42c8-bd18-2209f65aa753",
        "tenantName": "Veterinaria patitas",
        "summary": "«Veterinaria patitas» reactivada (estado resultante: ACTIVE)",
        "metadata": { "resultingStatus": "ACTIVE" },
        "ipAddress": "127.0.0.1"
      }
    ],
    "total": 29,
    "page": 1,
    "pageSize": 5
  }
  ```

#### `GET /api/platform/system`
- Response `200 OK`:
  ```json
  {
    "version": "1.0.0.0",
    "environment": "Development",
    "serverTime": "2026-11-29T23:43:20.700773",
    "uptimeSeconds": 16,
    "databaseConnected": true,
    "databaseLatencyMs": 1,
    "platformAppliedMigrations": 2,
    "platformPendingMigrations": [],
    "latestTenantMigration": "20261118030735_Catalogs",
    "tenants": [
      { "tenantId": "bb50a3d8-3254-454e-8f03-943271cb226f", "slug": "coryvet", "name": "Veterinaria coryvet", "schema": "t_coryvet", "lastMigration": "20261118030735_Catalogs", "status": "UpToDate", "error": null },
      { "tenantId": "8f04bd54-20ac-42c8-bd18-2209f65aa753", "slug": "patitas", "name": "Veterinaria patitas", "schema": "t_patitas", "lastMigration": "20261118030735_Catalogs", "status": "UpToDate", "error": null }
    ]
  }
  ```

---

## 3. Resultados de pruebas con `curl` y verificación en BD

| Prueba | Resultado | Detalle observado |
|---|---|---|
| Migración `PlatformPhase1` | PASS | `super@vet.local` quedó como `OWNER`; `coryvet` y `patitas` mantuvieron `ACTIVE`; `platform_audit_logs` creada. |
| Compilación en `vet_api_dev` | PASS | `0 Error(s)` (`docker logs` sin `error CS`). |
| Login superadmin — límite de intentos | PASS | 5 fallos → `401`; 6.º intento por correo → `429`. |
| Login superadmin exitoso | PASS | `200 OK`, JWT con `platform_role=OWNER`, `lastLoginAt` actualizado y evento `platform.login` en auditoría. |
| Ruta `/api/platform/me` sin token | PASS | `401 Unauthorized`. |
| Token de clínica contra `/api/platform/me` | PASS | `403` con `code: "not_superadmin"`. |
| 2FA TOTP: `setup`, `enable` (inválido y válido), login sin código, código inválido, código válido, `disable` | PASS | `enable` código malo → `400`; válido → `200`; login sin código → `401 code: "two_factor_required"`; código malo → `401`; código válido → `200` (y resetea `AttemptLimiter`); `disable` → `200`. |
| Equipo: `GET /team`, validación contraseña, `POST /team` (`SUPPORT`) | PASS | Contraseña débil → `400`; alta `SUPPORT` → `201`. |
| Políticas `OWNER` vs `SUPPORT` | PASS | `SUPPORT` en `GET /team`, `POST /tenants/{id}/suspend` y `POST /tenants/{id}/reactivate` → `403 code: "platform_owner_only"`. |
| Autoprotección de `OWNER` | PASS | `OWNER` intentando quitarse rol o deshabilitarse → `409`. |
| `POST /team/{id}/reset-password` y deshabilitación | PASS | Fija `SessionsRevokedAt`; token anterior del `SUPPORT` recibe `401 code: "session_revoked"`. |
| `DELETE /team/{id}/2fa` | PASS | `OWNER` desactiva el 2FA del miembro `SUPPORT` → `200`. |
| `GET /tenants` con filtros (`search`, `status` efectivo, `sort`, paginación) y conteos por schema | PASS | Devuelve `usersCount`, `branchesCount`, `customersCount`, `patientsCount` reales desde cada schema `t_*`. |
| `GET /tenants/{id}` detalle | PASS | Devuelve datos, notas, suspensión, usuarios y sucursales del schema de la clínica. |
| `POST /tenants` (alta en prueba) y `PUT /tenants/{id}` (como `SUPPORT`) | PASS | `201` en estado `TRIAL` (+14 días); edición por `SUPPORT` → `200`. |
| `POST /tenants/{id}/suspend` y `reactivate` | PASS | Sin motivo → `400`; con motivo → `200` (`SUSPENDED`); login de clínica suspendida → `403 code: "company_suspended"`; reactivar en prueba vigente → `TRIAL`; reactivar con prueba vencida → `EXPIRED`; reactivar `patitas` (`ACTIVE`) → `ACTIVE`. |
| `POST /tenants/{id}/extend-trial` | PASS | Extiende +7d sobre `TRIAL` y +5d sobre `EXPIRED` devolviendo `TRIAL`. |
| `POST /tenants/{id}/impersonate` | PASS | Sin motivo → `400`; con motivo → `200` con `{token, slug, url: "/<slug>/dashboard"}`; JWT con `impersonated_by` y `exp - nbf = 1800` s (30 min); accede a `/api/user/info` incluso tras `revoke-sessions`. |
| `POST /tenants/{id}/revoke-sessions` | PASS | Token de clínica emitido antes → `401 code: "session_revoked"`; token de impersonación sigue operativo. |
| `PUT /tenants/{id}/users/{userId}/enabled` | PASS | Deshabilitar usuario de clínica impide su login (`401`); rehabilitarlo vuelve a permitir acceso. |
| Enforcement de prueba vencida (`EXPIRED`) | PASS | Filtro `?status=EXPIRED` incluye `TRIAL` vencida (`status: "EXPIRED"`, `storedStatus: "TRIAL"`); login de usuario no admin (`ROLE_RECEPTIONIST`) → `403 code: "company_expired"`; login de `ROLE_ADMIN` → `200` y puede llamar `/api/user/info`, pero recibe `403 code: "company_expired"` en rutas de negocio (`/api/customers/list`). |
| Login clínica `coryvet` + `AttemptLimiter.Reset` | PASS | Fallo → `401`; login correcto (`admin`/`admin1234`, `X-Tenant: coryvet`) → `200` y limpia contador. |
| `GET /dashboard`, `GET /audit-log`, `GET /system` | PASS | Todos `200 OK` con métricas, filtros de auditoría, `uptimeSeconds > 0`, `databaseConnected: true` y migraciones `UpToDate` por empresa. |

Al finalizar las pruebas se eliminaron los datos temporales (`clinica-prueba`, su schema `t_clinica_prueba` y el admin `soporte@vet.local`), dejando `vet_dev` limpio con `super@vet.local` (`OWNER`, 2FA desactivado) y las clínicas `coryvet` y `patitas` (`ACTIVE`).

---

## 4. Notas técnicas y consideraciones para Fase 2

- **Timestamps en `PlatformDbContext`**: la convención existente del contexto usa `timestamp without time zone`. En Npgsql 10 escribir `DateTime` con `DateTimeKind.Utc` sobre ese tipo lanza `InvalidCastException`. Se centralizó `PlatformTime.UtcNow()` / `PlatformTime.UtcNowSeconds()` (UTC con `DateTimeKind.Unspecified`) y se corrigió `TrialEndsAt` en `TenantProvisioner`.
- **Restauración de estado al reactivar**: mientras no existan suscripciones (Fase 2), `ReactivateAsync` consulta el último evento `tenant.suspend` en `platform_audit_logs` para saber si `previousStatus` era `ACTIVE` (además de `TrialEndsAt == null` para clínicas preexistentes), y si tenía prueba evalúa `TrialEndsAt > nowUtc ? TRIAL : EXPIRED`. En Fase 2 convendrá sumar la comprobación de suscripción vigente (prioridad: suscripción vigente → `ACTIVE`, prueba vigente → `TRIAL`, si no → `EXPIRED`).
- **Propiedad de archivos de migración**: al generarse dentro de `vet_api_dev` (usuario `root`), los archivos `20261129233700_PlatformPhase1*.cs` quedaron con propietario `root:root` y permisos `644` (legibles por todos; si el usuario necesita editarlos localmente puede ejecutar `sudo chown`).
