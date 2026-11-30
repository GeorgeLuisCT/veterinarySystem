# Encargo: terminar la Fase 1 (base de plataforma) del backend de la veterinaria

Contexto obligatorio, leer antes de tocar nada:
- `docs/plan-superadmin-y-web-publica.md` (plan general; esta es la fila 1)
- `docs/adr/0001-multiempresa-por-schema.md` y `docs/adr/0002-urls-por-producto-y-empresa.md`
- Referencia funcional: `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/specs/modulo_14_superadmin.md` y el código de
  `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/backend/src/HotelSaas/Modules/Platform/` (SOLO LECTURA: no modificar el hotel).

## Reglas
- Backend .NET 10 en `backend/src/VetSaas`. Prohibidas las columnas `tenant_id`: plataforma en el schema `platform` (`PlatformDbContext`),
  datos de cada clínica en su schema (`TenantDbContext`, se abre un ámbito con `ITenantContext.Use(tenant)` como en
  `TenantProvisioner.MigrateAndSeedAsync`).
- Convenciones de la veterinaria (NO las del hotel): rutas bajo `/api/platform/*`, JSON plano sin sobre `{success,data}`, errores con las
  excepciones de `Shared/Application/Exceptions.cs` (`CodedException` + `ErrorCodes` para códigos estables). Comentarios en español.
- No tocar el frontend ni hacer commits. No borrar ni revertir cambios existentes sin commit (hay trabajo en curso del usuario).

## Ya hecho (no rehacer)
- `TenantStatus` con TRIAL/ACTIVE/EXPIRED/SUSPENDED/CANCELLED, estado efectivo (`TenantStatusRules`), `TenantInfo` con `TrialEndsAt` y
  `SessionsRevokedAt` (`Shared/Infrastructure/Tenancy/TenantContext.cs`).
- Campos nuevos en `Tenant` (Ruc, contacto, notas, suspensión, `SessionsRevokedAt`), `PlatformRole` (OWNER/SUPPORT), campos 2FA, `LastLoginAt`
  y `SessionsRevokedAt` en `PlatformAdmin`, entidad `PlatformAuditLog` y su `DbSet` (`Modules/Platform/Domain/PlatformEntities.cs`,
  `Shared/Infrastructure/Persistence/PlatformDbContext.cs`).
- Altas en prueba gratis (`Billing:TrialDays`, 14) en `TenantProvisioner`, con `StartActive`, `ContactPhone`, `Ruc` en `NewTenant`.
- Enforcement de estado y de sesiones cerradas en `TenantMiddleware` (`Shared/Infrastructure/Tenancy/TenantRegistry.cs`) y en el login
  (`Modules/Users/Application/UserServices.cs`).
- `AttemptLimiter` compartido (`Shared/Infrastructure/Security/AttemptLimiter.cs`).
- `Modules/Platform/Application/PlatformSecurity.cs`: `TotpService`, `IPlatformActor`, `IPlatformAuditService` (+ `PagedResponse<T>`).
  Puede tener errores de compilación: revisarlo.

## Por hacer
1. `AttemptLimiter.Reset(string key)` y usarlo tras un login correcto (usuarios de clínica en `Modules/Users/Endpoints/UserEndpoints.cs` y superadmin).
2. `JwtService`: `CreatePlatformToken(adminId, email, role)` con el claim `AppClaims.PlatformRole`; `CreateImpersonationToken(...)` = token de
   usuario de clínica con claim `AppClaims.ImpersonatedBy` (correo del superadmin) y 30 minutos de vida.
3. Login de superadmin (`POST /api/platform/auth/login`, cuerpo `{email, password, code?}`): límite 5 intentos por correo y 30 por IP en 15 min
   (429); si el admin tiene 2FA y no manda `code` → 401 con código `two_factor_required`; código inválido → 401; actualizar `LastLoginAt`; auditar.
4. Políticas en `Program.cs`: `SuperAdmin` (ya existe) y `PlatformOwner` (claim `platform_role=OWNER`; si falla → 403 `platform_owner_only`).
   Filtro en todo el grupo `/api/platform` (salvo login) que cargue el admin y rechace si está inactivo o si el `nbf` del token es anterior a su
   `SessionsRevokedAt` (401 `session_revoked`).
5. Equipo (`/api/platform/team`, solo OWNER): listar, crear (contraseña ≥10, una mayúscula y un número), actualizar nombre/rol/habilitado
   (nadie se quita su propio acceso u OWNER; siempre debe quedar al menos un OWNER habilitado; deshabilitar fija `SessionsRevokedAt`),
   restablecer contraseña (fija `SessionsRevokedAt`), quitar 2FA. Mi cuenta: `GET /api/platform/me`, `POST /me/2fa/setup|enable|disable`.
   Portar la lógica de `PlatformTeamService.cs` del hotel. Todo auditado.
6. Empresas (mantener `/api/platform/tenants`, ampliarlo):
   - `GET /` paginado con `search` (nombre, slug, correo), `status` (efectivo), `sort`, `page`, `pageSize`; cada fila con estado efectivo,
     `TrialEndsAt`, contacto, conteos (usuarios, sucursales, clientes, pacientes) leídos del schema de la clínica.
   - `GET /{id}` detalle: datos, notas, suspensión, conteos, usuarios (id, usuario, nombre del empleado, correo, roles, activo) y sucursales.
   - `PUT /{id}` editar nombre, RUC, contacto y notas. `POST /{id}/suspend {reason}` y `POST /{id}/reactivate` (solo OWNER; reactivar
     devuelve el estado natural: prueba vigente → TRIAL, si no → EXPIRED; ACTIVE si estaba activa). `POST /{id}/extend-trial {days}`.
     `POST /{id}/revoke-sessions` (fija `SessionsRevokedAt` truncado al segundo). `PUT /{id}/users/{userId}/enabled {isEnabled}`.
     `POST /{id}/impersonate {reason}` (motivo obligatorio; usa el primer ROLE_ADMIN activo; devuelve `{token, slug, url: "/<slug>/dashboard"}`).
   - Invalidar `ITenantRegistry` tras cada cambio de estado. Auditar todo con `TenantId`.
   - Mantener `POST /` (alta) y quitar los viejos `/{id}/suspend` sin motivo y `/{id}/activate` si chocan.
7. `GET /api/platform/dashboard`: total, por estado efectivo, nuevas del mes, pruebas que vencen en 7 días, altas de los últimos 30 días por
   día, últimas 5 altas. `GET /api/platform/audit-log` con filtros (usa `IPlatformAuditService.QueryAsync`).
   `GET /api/platform/system`: versión, entorno, hora, uptime, BD conectada y latencia, y por cada empresa su última migración aplicada
   frente a la última del código.
8. Registrar los servicios en `ModuleRegistration.cs`.
9. Migración EF del contexto de plataforma, llamada `PlatformPhase1`, en `Shared/Infrastructure/Persistence/Migrations/Platform`. Comprobar
   que el superadmin existente queda como OWNER y las clínicas existentes como ACTIVE.

## Cómo compilar y probar
- La API corre en el contenedor `vet_api_dev` (`dotnet watch`, puerto 8085), sobre el SDK 10 y PostgreSQL `vet_pg_dev` (puerto 5544, vet/vet,
  BD `vet_dev`). Errores: `docker logs --since 2m vet_api_dev 2>&1 | grep "error CS"`.
- Para crear la migración: `docker exec vet_api_dev bash -c 'dotnet tool install -g dotnet-ef >/dev/null 2>&1; export PATH=$PATH:/root/.dotnet/tools; cd /app/src/VetSaas && dotnet ef migrations add PlatformPhase1 --context PlatformDbContext -o Shared/Infrastructure/Persistence/Migrations/Platform'`
  (si choca con `dotnet watch`, `docker restart vet_api_dev` después).
- Credenciales de desarrollo: superadmin `super@vet.local` / `superadmin-dev-1234`; clínica `coryvet`, usuario `admin` / `admin1234`.
- Probar con curl todos los endpoints nuevos y los casos de error (2FA, límites, OWNER vs SUPPORT, prueba vencida → 403 `company_expired`
  para no administradores, suspendida → 403 `company_suspended`, sesiones cerradas → 401 `session_revoked`).

## Al terminar
- Marcar la fase 1 como hecha en `docs/plan-superadmin-y-web-publica.md` y escribir `docs/handoff/fase-1-resultado.md` con: archivos tocados,
  endpoints con ejemplo de request/response, resultado de cada prueba con curl y lo que haya quedado pendiente o dudoso.
