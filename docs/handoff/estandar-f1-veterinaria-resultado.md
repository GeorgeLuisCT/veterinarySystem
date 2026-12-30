# Estandarización fase 1 (ADR 0003 §1–4) en la veterinaria: resultado

Rama `feat/dotnet-backend`, sin push. Fecha: 2026-12-19.

## Qué se hizo

- **Cuentas**: `users.username` eliminado; `users.email` NOT NULL, normalizado y único por clínica. Semillas, `NewTenant`
  (`AdminEmail`), registro público, alta desde el panel y DTOs (`loginEmail`) ajustados. Contraseña de 8 a 128 caracteres.
  `PATCH /api/user/{id}/email` para que el admin corrija el correo de acceso.
- **Contraseñas** (cambio del coordinador sobre el ADR): un único `BcryptPasswordHasher` con BCrypt 12 sobre
  `base64(SHA-256(contraseña))` y prefijo `$bcrypt-sha256$`; los hashes `$2…` heredados se aceptan y se rehacen al iniciar sesión
  (clínicas y superadmin).
- **Sesión**: access JWT de 15 min (`sub`, `email`, `tenant`, `tenant_schema`, roles, sucursal, `jti`) y refresh opaco (hash SHA-256)
  de 30 días, rotativo por familia con detección de reuso. `/api/auth`: login, refresh, logout, me, select-branch, change-password,
  forgot-password, reset-password. Estados `USER_DISABLED`, `COMPANY_SUSPENDED`, `COMPANY_EXPIRED`, `NO_ACTIVE_BRANCH` después de validar
  la contraseña. Límites de intentos del ADR con `429` + `Retry-After`.
- **Superadmin**: `/api/platform/auth/*` con correo + contraseña + TOTP obligatorio (flujo de configuración con token corto), refresh
  rotativo, recuperación y cambio de contraseña.
- **Correo**: `IEmailSender` + `platform.email_outbox` encolado en la transacción del llamador, `EmailDispatcher` con reintentos
  (30 s → 4 h, 6 intentos), proveedores Console/Smtp (MailKit)/Resend, plantillas en español (recuperación y aviso de cambio).
- **Errores**: cuerpo único `{code, message, errors, traceId}` para todo error (incluye FluentValidation, JSON roto → `BAD_INPUT` con el
  campo, 404/405 sin cuerpo, 413/415, conflictos de base); catálogo `ErrorCodes`; niveles de registro del ADR.
- **App** (`veterinarysystemfront`): login con correo (sin «recordar usuario»), BFF en `app/[empresa]/api/` (login, logout, refresh,
  select-branch, change-password, impersonate, proxy) con cookies HttpOnly/Secure/Lax/`Path=/<clínica>`, renovación en proxy y
  middleware, `/<clínica>/forgot-password` y `/<clínica>/reset-password`, alta de usuarios con correo, `api-server.ts` lee la cookie
  HttpOnly. Se quitó `js-cookie`.
- **vet-admin**: login con TOTP y configuración obligatoria con QR, cookies HttpOnly access/refresh, proxy y middleware que renuevan,
  `/forgot-password`, `/reset-password`, cambio de contraseña en «Mi cuenta» (sin desactivar 2FA), alta de clínica con correo.
- **vet-public**: registro sin usuario, contraseña 8–128, lectura del nuevo cuerpo de error.
- **Docs**: `CLAUDE.md` (nuevo), `README.md`, `docs/autenticacion.md`, `docs/correo.md`. `docker-compose.yml` con variables de
  correo y URLs base (se quitaron `AdminUsername` y `Jwt__ExpirationMs`).

## Commits

| Commit | Bloque |
|---|---|
| `a185cbd` | backend: formato único de errores |
| `f463bc1` | backend: correo transaccional |
| `d38ac31` | backend: cuentas con correo, sesión, recuperación, 2FA del superadmin, migraciones y pruebas |
| `c3fbfcb` | backend: hasher BCrypt sobre SHA-256 con prefijo y rehash |
| `896b223` | app de clínicas |
| `50a5616` | vet-admin |
| `c8831a0` | vet-public |
| `a63c825` | documentación |
| (este) | resultado |

Los tres primeros se separaron por archivos de un mismo cambio: **solo compila la serie completa** (`a185cbd` y `f463bc1` por separado
no compilan).

## Verificación (números reales)

- Backend `./build.sh build`: 0 errores (12 avisos preexistentes).
- Backend `./build.sh test`: **52/52 en verde** (30 de precios previas + 22 nuevas: flujo de autenticación, formato de error,
  límites, superadmin con TOTP, hasher y rehash) con PostgreSQL 16 real por Testcontainers.
- `npm run lint`: sin errores en las tres apps (la app conserva avisos preexistentes). `tsc --noEmit` limpio en las tres.
- `npm run build`: correcto en las tres (compiladas en una copia aparte para no pisar el `.next` del `vet_web_dev` que estaba corriendo).
- Prueba en vivo con la base de desarrollo (`vet_pg_dev`), backend y builds de producción de los frontends en puertos temporales:
  - API: forgot → correo en el log (Console) → reset → login con la nueva; reuso del token de reset 401; refresh rota; reuso revoca la
    familia; login fallido `INVALID_CREDENTIALS`; JSON roto `BAD_INPUT` con el campo; método no permitido `NOT_FOUND` con cuerpo.
  - App (BFF): login deja `vet_at`/`vet_rt` HttpOnly con `Path=/coryvet`; proxy con cookie; access borrado → el proxy renueva y rota;
    logout revoca y el proxy responde 401 `UNAUTHENTICATED`; `/coryvet/dashboard` sin sesión → 307 a `/coryvet/login`; forgot/reset por
    el proxy; páginas `/forgot-password` y `/reset-password` 200.
  - vet-admin: login sin 2FA → cookie de configuración → setup (QR) → activate con código TOTP → sesión; renovación en proxy y en
    middleware; login sin código `TWO_FACTOR_REQUIRED`; el proxy no deja pasar `auth/login`; forgot con enlace al panel; logout.
  - vet-public contra la API: errores `VALIDATION_ERROR` y `CONFLICT` con el cuerpo nuevo.
- Estado de desarrollo restaurado: contraseña de `admin@coryvet.local` vuelta a `admin1234` (documentada en fase 1) por el flujo de
  reset; 2FA de `super@vet.local` vuelto a «sin configurar» (como estaba). Servidores y contenedores que levanté, detenidos; `vet_pg_dev`
  queda detenido como estaba; `vet_web_dev` no se tocó.

## Decisiones no cubiertas por el ADR (opción más segura o estándar)

1. Clínica **vencida**: el administrador sí entra (para renovar); el resto recibe `COMPANY_EXPIRED`.
2. `BusinessRuleException` pasa de 409 a **422 `BUSINESS_RULE`**; duplicados son `409 CONFLICT`.
3. En los endpoints de autenticación la clínica sale **solo** de `X-Tenant` (sin respaldo por subdominio o clínica única).
4. `USER_DISABLED`, `COMPANY_*` y `NO_ACTIVE_BRANCH` responden **403**.
5. `change-password` con la contraseña actual equivocada responde **400** en `currentPassword` (un 401 haría que el BFF intente renovar).
6. 2FA del superadmin: configuración obligatoria con token corto en el primer login; se quitó desactivarlo por uno mismo (lo reinicia un
   OWNER). Restablecer la contraseña no salta el 2FA.
7. `select-branch` rota el refresh con la sucursal elegida; prohibido en sesión de soporte (impersonación, sin refresh, 30 min).
8. Revocar sesiones no invalida el access ya emitido (≤ 15 min): no hay consulta a la base por petición.
9. Las renovaciones simultáneas del mismo refresh se comparten en el BFF (10 s) para no disparar la detección de reuso.
10. `email_outbox` vive en el schema `platform` (la veterinaria no tiene `control`); se inserta por SQL con la conexión del llamador.
11. El prefijo de autenticación sigue siendo `/api/auth` (la veterinaria no usa `/api/v1`).
12. La semilla de migración rellena `users.email` desde `employees.email` y, si falta, con `usuario<id>@sin-correo.local`.
13. Superadmin del bootstrap sigue exigiendo ≥ 12 caracteres en la configuración (la política de cuentas es 8–128).
14. Los errores de GraphQL (`/api/reports/graphql`) mantienen el formato de GraphQL.

## Hallazgos

- La app guardaba el JWT en una cookie legible por JS (`js-cookie`) y el panel usaba un token de 24 h sin refresh.
- `team-switcher.tsx` evaluaba el resultado `void` de `selectBranch` (error de tipos que ya existía); corregido.
- El límite de intentos es en memoria por instancia: con varias réplicas cada una cuenta por separado.

## Sin verificar / pendiente

- Envío real por SMTP o Resend (solo se probó Console y la lógica de reintentos con pruebas de la bandeja).
- Prueba visual en navegador de las pantallas nuevas (login con correo, recuperación, QR del 2FA, «Mi cuenta»); se verificó por HTTP y
  build, no con un navegador.
- Sesión de soporte (impersonación) de punta a punta en el navegador: la ruta `auth/impersonate` compila, no se ejercitó en vivo.
- Pantalla para editar el correo de acceso de un usuario (el endpoint existe; la UI no).
- ADR 0003 §5–10 (zona horaria, mapa de permisos, auditoría, UUID, ESLint 9/TanStack/RHF en el panel, CI, `/health/ready`) son fases
  siguientes. Los ids siguen siendo `long`.
- El aviso de dotnet-ef 10.0.1 frente al runtime 10.0.15 es inocuo pero conviene subir la herramienta.
