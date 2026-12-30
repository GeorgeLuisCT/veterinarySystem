# Autenticación y sesión

Implementa el ADR 0003 §1, §2 y §4 (`docs/adr/0003-estandar-comun-de-los-saas.md`) sobre el ADR 0002 (la clínica sale de la URL).

## Cuentas

- Se entra con **correo y contraseña**. No hay nombre de usuario. La clínica sale de la URL (`/<clínica>/login`) y viaja en la
  cabecera `X-Tenant`; nunca se escribe en el formulario.
- `users.email` (schema de cada clínica) es NOT NULL, único y se guarda normalizado (`trim` + minúsculas, `Emails.Normalize`).
  Puede diferir del correo de contacto del empleado (`employees.email`); en la API se expone como `loginEmail`.
- Contraseñas: 8 a 128 caracteres, sin reglas de mayúsculas o números (`PasswordPolicy`). Se guardan con BCrypt factor 12 aplicado a
  `base64(SHA-256(contraseña UTF-8))`, con el prefijo `$bcrypt-sha256$` (único componente: `BcryptPasswordHasher`). Un hash `$2…` sin
  prefijo (semillas o datos anteriores) se acepta y se vuelve a guardar con el esquema nuevo al iniciar sesión.
- El admin de una clínica nueva (registro público, panel de superadmin o `Tenancy:BootstrapTenant`) se crea con `AdminEmail`.
- El administrador de la clínica puede cambiar el correo de acceso de un usuario: `PATCH /api/user/{id}/email`.

## Tokens

| Token | Forma | Vida | Dónde se guarda |
|---|---|---|---|
| Access | JWT HS256 con `sub` (id de usuario), `email`, `tenant`, `tenant_schema`, `userId`, `employeeId`, `roles`, `branchId`, `jti` | 15 min (`Jwt:AccessTokenMinutes`) | Cookie HttpOnly `vet_at` |
| Refresh | 32 bytes aleatorios base64url; en la base solo su SHA-256 (`refresh_tokens.token_hash`) | 30 días deslizantes (`Jwt:RefreshTokenDays`) | Cookie HttpOnly `vet_rt` |

- El refresh es **rotativo por familia** (`family_id`): cada uso lo revoca de forma atómica y emite otro de la misma familia. Si llega uno
  ya revocado (reuso) se revoca **toda la familia** y responde `401 TOKEN_INVALID`.
- El refresh guarda la sucursal elegida (`branch_id`); `select-branch` rota el refresh con la sucursal nueva.
- «Cerrar sesiones de la clínica» (superadmin) usa `SessionsRevokedAt`: el refresh emitido antes falla con `SESSION_REVOKED`.
- Revocar no invalida el access ya emitido: vive como máximo 15 minutos (no hay consulta a la base por petición).

## Endpoints (`/api/auth`, cabecera `X-Tenant` obligatoria)

| Método y ruta | Cuerpo | Notas |
|---|---|---|
| `POST login` | `{email, password}` | `{accessToken, refreshToken, expiresIn, branches, tokenType}`; `branches` solo si hay más de una sucursal |
| `POST refresh` | `{refreshToken}` | Rota el refresh |
| `POST logout` | `{refreshToken}` | Revoca el refresh (idempotente) |
| `GET me` | | Datos del usuario y la clínica |
| `POST select-branch` | `{branchId, refreshToken}` | Prohibido en sesión de soporte. `branchId` nulo o el UUID nulo = «Todas las sucursales» (sesión sin sucursal): solo con más de una sucursal activa, si no 403. La app lo ofrece solo en las pantallas de `config/consolidated-views.ts` |
| `POST change-password` | `{currentPassword, newPassword, refreshToken?}` | Conserva la familia del refresh dado y revoca las demás; contraseña actual mal → 400 en `currentPassword` |
| `POST forgot-password` | `{email}` | **Siempre 200** con el mismo mensaje |
| `POST reset-password` | `{token, newPassword}` | Token inválido, usado o vencido → `401 TOKEN_INVALID`; revoca todos los refresh |

Recuperación: token de 32 bytes (hash SHA-256 en `password_reset_tokens`), **60 minutos**, **un solo uso**; pedir otro invalida los
anteriores. El enlace es `{App:BaseUrl}/<clínica>/reset-password?token=…` y sale por la bandeja de correo (`docs/correo.md`). Al
restablecer o cambiar la contraseña se envía un aviso «password_changed».

### Estados que impiden entrar (solo después de validar la contraseña)

| Caso | Respuesta |
|---|---|
| Correo, contraseña o clínica inexistente | `401 INVALID_CREDENTIALS` (mismo mensaje y tiempo similar) |
| Usuario desactivado | `403 USER_DISABLED` |
| Clínica suspendida | `403 COMPANY_SUSPENDED` |
| Clínica vencida | `403 COMPANY_EXPIRED` para todos menos el administrador, que entra para renovar (las rutas bloqueadas responden según el middleware de suscripción) |
| Sin sucursales activas | `403 NO_ACTIVE_BRANCH` |

### Límite de intentos (`AttemptLimiter`, en memoria por instancia)

| Clave | Límite |
|---|---|
| Login por correo + clínica | 10 / 15 min (se limpia al entrar) |
| Login por IP | 30 / 15 min |
| forgot-password por correo + clínica | 5 / hora |
| forgot-password y reset-password por IP | 20 / hora |
| change-password por usuario | 10 / 15 min |

Al pasarse: `429 TOO_MANY_ATTEMPTS` con `Retry-After`.

## Superadministrador (`/api/platform/auth`)

Mismo esquema con tablas en el schema `platform` (`platform_refresh_tokens`, `platform_password_reset_tokens`) y **2FA TOTP obligatorio**:

1. `POST login {email, password, code?}`. Si el 2FA aún no está configurado responde `{twoFactorSetupRequired: true, setupToken}` (token
   de 10 minutos que solo sirve para configurarlo) y no abre sesión. Configurado: sin `code` → `401 TWO_FACTOR_REQUIRED`; código mal →
   `401 TWO_FACTOR_INVALID`.
2. `POST 2fa/setup {setupToken}` → `{secret, otpAuthUri}` (QR).
3. `POST 2fa/activate {setupToken, code}` → activa el 2FA y abre la sesión.
4. `refresh`, `logout`, `forgot-password`, `reset-password` (enlace `{App:AdminBaseUrl}/reset-password?token=…`), `GET me`,
   `POST change-password`.

El 2FA ya no se puede desactivar por uno mismo; si se pierde el teléfono, un OWNER lo reinicia desde «Equipo» (cierra sus sesiones) y el
siguiente login vuelve a pedir la configuración. Restablecer la contraseña no salta el 2FA.

## Sesión en el navegador (BFF)

Ningún token es legible por JavaScript.

- **App de clínicas** (`veterinarysystemfront`): route handlers en `src/app/[empresa]/api/`:
  `auth/login`, `auth/logout`, `auth/refresh`, `auth/select-branch`, `auth/change-password`, `auth/impersonate` y el proxy
  `proxy/[...path]`. Las cookies son `HttpOnly`, `Secure` si la petición llegó por https (`X-Forwarded-Proto`), `SameSite=Lax`,
  `Path=/<clínica>`. El cliente axios (`services/api.tsx`) llama a `/<clínica>/api/proxy/...`; el proxy agrega `Authorization` y
  `X-Tenant`, y ante un 401 renueva con el refresh y reintenta una vez. El middleware renueva antes de pintar `/<clínica>/dashboard` si el
  access venció. Las renovaciones simultáneas con el mismo refresh se comparten (10 s) para no disparar la detección de reuso.
  Código común en `src/lib/auth/`. El backend se alcanza desde el servidor de Next con `INTERNAL_API_URL`.
- **Sesión de soporte** (impersonación): el panel abre `/<clínica>/login#impersonate=<token>`; la página lo envía a
  `auth/impersonate`, que lo comprueba contra el backend y lo guarda en la cookie. No tiene refresh: dura lo que el token (30 min).
- **Panel de superadmin** (`vet-admin`): `src/app/api/session/*` (login, `2fa/setup`, `2fa/activate`, refresh, logout,
  change-password) y el proxy `src/app/api/platform/[...path]`. Cookies `vet_admin_at`, `vet_admin_rt` y, mientras se configura el 2FA,
  `vet_admin_2fa_setup`, con `Path=/`.

## Errores

Todo error de la API responde `{ "code", "message", "errors", "traceId" }` (catálogo en `Shared/Application/Exceptions.cs`,
`ErrorCodes`). `ExceptionMiddleware` traduce excepciones; JSON roto o tipos mal formados → `400 BAD_INPUT` con el campo; validación →
`400 VALIDATION_ERROR` con todos los campos. Registro: 400/404/409/422 Information sin traza, 401/403/429 Warning con el usuario,
5xx Error con traza. Los errores de GraphQL (`/api/reports/graphql`) conservan el formato de GraphQL.

## Pruebas

`backend/src/VetSaas.Tests` (xUnit + Testcontainers con PostgreSQL 16 real; con `VET_TEST_DB` usa un servidor existente y una base
temporal). `AuthFlowTests`, `PlatformAuthTests`, `PasswordHasherTests`. Correr con `backend/build.sh test`.
