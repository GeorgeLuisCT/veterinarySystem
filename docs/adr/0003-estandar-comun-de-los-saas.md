# ADR 0003: Estándar común de arquitectura de los SaaS de Gaedet (veterinaria, ferretería y hotel)

- **Estado:** aceptado (2026-12-08)
- **Aplica a:** `VeterinarySystem/veterinarySystem`, `GaedetHardwareStore/gaedet-hardware-store`, `GaedetHotel/gaedet-hotel`.
  No aplica a `sunat-einvoicing-service` (servicio de infraestructura, no un SaaS de negocio).
- **Copia idéntica** en los tres repositorios (veterinaria y hotel: `docs/adr/`; ferretería: `specs/adr/`). Si se cambia, se cambia en los tres.
- Complementa al ADR 0002 (URLs por producto y empresa). Lo que aquí no se dice queda a criterio de cada producto.

## Contexto
Los tres SaaS comparten base (.NET 10 Minimal API, PostgreSQL con un schema por empresa, Next.js, ADR 0002), pero cada uno resolvió a su
manera lo transversal: inicio de sesión (usuario vs correo), recuperación de contraseña (solo el hotel), forma de los errores (tres
distintas), dónde vive la sesión en el navegador, hora local, permisos, auditoría, pruebas y herramientas del frontend. Ninguno tiene
usuarios reales ni está en producción, así que se puede alinear sin compatibilidad hacia atrás.

## Decisiones

### 1. Cuentas e inicio de sesión
- **Se entra con correo y contraseña.** La empresa sale de la URL (ADR 0002, cabecera `X-Tenant`), nunca de un campo del formulario.
  No existe nombre de usuario aparte.
- El correo es **único por empresa**, se guarda **normalizado** (`trim` + minúsculas) y se compara así. Columna `email` NOT NULL con índice
  único en la tabla de usuarios del schema de la empresa (o de `control`, según dónde viva el usuario en cada producto).
- Contraseñas con **BCrypt, factor 12, sobre SHA-256 previo**: se calcula `base64(SHA-256(contraseña en UTF-8))` y a eso se le aplica
  BCrypt (BCrypt solo usa los primeros 72 bytes; así cuentan los 128 caracteres). El hash guardado lleva el prefijo `$bcrypt-sha256$`
  (como Django/passlib). Un hash `$2…` sin prefijo (semillas o importaciones antiguas) se acepta y se vuelve a guardar con el esquema
  nuevo al iniciar sesión. Mínimo 8 caracteres, máximo 128, sin exigir mayúsculas ni números. Error de credenciales **genérico** (no revela si existe la
  empresa, el correo o si la contraseña es la que falló): `401 INVALID_CREDENTIALS`.
- **Access token** JWT HS256 de **15 minutos** con claims `sub`, `tenant` (slug), `tenant_schema` (si el producto lo usa), roles/permisos.
- **Refresh token** opaco (32 bytes aleatorios, base64url), guardado **solo como hash SHA-256**, **30 días**, **rotativo**: cada `refresh`
  lo revoca y emite otro de la misma familia; si llega uno ya revocado (reuso) se revoca **toda la familia** y responde 401.
- Endpoints (prefijo de autenticación de cada producto; en código nuevo, `/api/v1/auth`):
  `POST login`, `POST refresh`, `POST logout` (revoca el refresh), `GET me`, `POST change-password` (pide la actual; revoca los demás
  refresh), `POST forgot-password`, `POST reset-password`.
- **Recuperación de contraseña:**
  - `forgot-password {email}` responde **siempre 200** con el mismo mensaje, exista o no el correo.
  - Token de 32 bytes aleatorios, guardado como hash SHA-256, **vence a los 60 minutos**, **un solo uso**; emitir uno nuevo invalida los
    anteriores del usuario.
  - El enlace va por correo: `https://<producto>-app.gaedet.com/<empresa>/reset-password?token=…` (base configurable por entorno).
  - `reset-password {token, newPassword}` cambia la contraseña, marca el token usado y **revoca todos los refresh** del usuario.
  - El superadministrador de la plataforma tiene el mismo flujo en su panel (`<producto>-admin.gaedet.com/reset-password`).
- **Límite de intentos** (respuesta `429 TOO_MANY_ATTEMPTS` con `Retry-After`): login 10 por correo+empresa y 30 por IP cada 15 min;
  forgot-password 5 por correo y 20 por IP por hora.
- **Superadministrador**: mismo esquema de correo + contraseña y **2FA TOTP obligatorio** (secreto cifrado, nunca expuesto).
- Usuario desactivado o empresa suspendida/vencida: el login responde con su código (`USER_DISABLED`, `COMPANY_SUSPENDED`,
  `COMPANY_EXPIRED`) **solo después** de validar la contraseña.

### 2. Sesión en el navegador
- Los tokens **no son legibles por JavaScript**: el frontend usa un **BFF** en Next (route handlers `app/[empresa]/api/...`) que hace login,
  refresh y logout contra el backend y guarda access y refresh en **cookies `HttpOnly`, `Secure` (en https), `SameSite=Lax`,
  `Path=/<empresa>`** (ADR 0002). Las llamadas del navegador van al proxy del mismo origen, que adjunta `Authorization` y `X-Tenant`.
- El estado de la interfaz (nombre, roles, sucursal elegida) puede guardarse en el cliente; los tokens no.
- Referencia implementada: `gaedet-hardware-store/frontend` (`lib/auth/session.ts`, `app/[empresa]/api/proxy/[...path]/route.ts`).

### 3. Correo transaccional
- Interfaz `IEmailSender` y **bandeja de salida** (tabla `email_outbox` en `control`) que un servicio en segundo plano envía con
  reintentos; la operación que pide el correo solo encola (en la misma transacción si la hay).
- Proveedores por configuración `Email:Provider`: `Console` (desarrollo: escribe el correo en el log), `Smtp` (MailKit) y `Resend`.
- Remitente y URL base de los enlaces por variables de entorno. Referencia: `gaedet-hotel/docs/correo.md`.

### 4. Errores de la API
- Cuerpo único para **todo** error:
  ```json
  { "code": "VALIDATION_ERROR", "message": "Texto para el usuario, en español", "errors": [{ "field": "email", "message": "…" }], "traceId": "…" }
  ```
  `errors` solo en validación (puede ser `null`); `traceId` = `HttpContext.TraceIdentifier`.
- `code` en `UPPER_SNAKE_CASE`, de un **catálogo** en el código (una clase de constantes). Comunes: `BAD_INPUT` (400, cuerpo ilegible),
  `VALIDATION_ERROR` (400), `UNAUTHENTICATED` (401), `INVALID_CREDENTIALS` (401), `TOKEN_INVALID` (401), `FORBIDDEN` (403),
  `TENANT_MISMATCH` (403), `NOT_FOUND` (404), `CONFLICT` (409), `BUSINESS_RULE` u otro código propio (422), `TOO_MANY_ATTEMPTS` (429),
  `INTERNAL_ERROR` (500, sin detalle interno).
- Un middleware central traduce excepciones a este cuerpo; JSON roto o tipos mal formados dan 400 `BAD_INPUT` con el campo.
- Respuestas exitosas: el DTO directamente. **Excepción aceptada:** el hotel conserva su envoltorio `ApiResponse{data,message,errors}` en
  las respuestas exitosas (reescribirlo no aporta), pero sus errores llevan además `code` y `traceId`.
- Registro: 4xx de entrada como Information sin traza; 401/403/429 Warning; 5xx Error con traza.

### 5. Hora y fechas
- En la base todo es `timestamptz` en UTC. «Hoy», cierres de caja y reportes por día se calculan con la **zona horaria de la sucursal**
  (o de la empresa si el producto no tiene zona por sucursal) mediante una interfaz inyectable (`IBranchClock` o equivalente), nunca con
  `DateTime.UtcNow.Date` ni con la hora del servidor. Zona por defecto `America/Lima`.

### 6. Permisos y módulos vendibles
- Permisos como **catálogo de códigos** (`modulo.accion`) asignados a roles editables por la empresa.
- Cada endpoint de negocio declara su permiso en **un mapa central**; al arrancar, la API **falla si hay un endpoint sin clasificar**
  (como `EndpointPermissionMap` del hotel). Lo público y lo de plataforma se marcan explícitamente como tales.
- Igual para los módulos de pago: mapa central `FeatureGateMap` con verificación al arrancar.
- **Alcance por sucursal**: toda sucursal que llegue en la petición (ruta, query o cuerpo) y todo registro leído o modificado por id
  se compara con las sucursales asignadas al usuario mediante **un único servicio** (en el hotel `IBranchAccessService`, en la
  veterinaria `IBranchScope`). Una sucursal pedida ajena → 403; un registro de una sucursal ajena → 404 (no revela que existe).
  «Todas las sucursales» solo con más de una sede asignada y permiso para la vista consolidada, y devuelve solo sus sedes. Un
  endpoint nuevo que reciba sucursal sin pasar por el servicio debe hacer fallar el arranque o una prueba que recorre los endpoints.

### 7. Auditoría
- Tabla `audit_logs` **solo de anexado** (sin UPDATE/DELETE, reforzado en PostgreSQL), con catálogo único de eventos, autor, IP,
  empresa/sucursal, antes→después y marca de soporte/impersonación. Se registra en la misma transacción que el cambio.
- Obligatorio para: dinero (cobros, caja, anulaciones), accesos (login, cambio/recuperación de contraseña, roles y permisos) y datos de
  clientes. Referencia: `gaedet-hotel/docs/trazabilidad.md`.

### 8. Identificadores y datos
- Claves primarias **UUID** (en código nuevo, `Guid.CreateVersion7()` generado por la aplicación). Tablas y columnas en `snake_case`.
  Borrado lógico con columna de fecha de eliminación. Dinero en `numeric`, nunca `float`/`double`.
- Migraciones: **versionadas, en el repositorio, aplicadas al arrancar a `control` y a cada schema de empresa**. Se mantiene la
  herramienta de cada producto (EF Core Migrations en hotel y veterinaria; SQL estilo Flyway en ferretería): cambiarla no aporta y
  arriesga; lo que se exige es lo anterior.

### 9. Frontend
- Next.js **15.5+ con React 19** (la ferretería ya está en 16; los demás suben cuando se toquen), TypeScript estricto, **Tailwind v4**,
  shadcn/ui, **TanStack Query** para datos del servidor, **React Hook Form + zod** para formularios, `sonner` para avisos,
  **ESLint 9 con configuración plana** (`eslint.config.mjs`) y `npm run lint` sin errores.
- Cliente de API único por app que interpreta el cuerpo de error del punto 4 (muestra `message`, marca campos con `errors`, cierra sesión
  ante 401 tras fallar el refresh).

### 10. Calidad, despliegue y documentación
- Pruebas: xUnit con **PostgreSQL real** (Testcontainers o el contenedor del proyecto); prohibido SQLite/InMemory. Como mínimo, pruebas
  del flujo de autenticación completo, del aislamiento entre empresas y del mapa de permisos.
- **CI en GitHub Actions** por repositorio: compilar y probar el backend, `lint` y `build` de cada frontend, en cada push y PR.
- Salud: `GET /health` (vivo) y `GET /health/ready` (base de datos).
- Cada repositorio tiene `CLAUDE.md` (contexto, reglas, cómo compilar y probar), `README.md` y sus ADR numerados en una carpeta.

## Consecuencias
- Veterinaria: cambia el login de usuario a correo, agrega refresh rotativo, recuperación, correo, BFF con cookies HttpOnly, formato de
  error, mapa de permisos y auditoría; migra ids `long` a UUID.
- Ferretería: agrega recuperación, correo, límite de intentos, 2FA del superadmin, hora por sucursal, mapa de permisos, auditoría completa
  y Tailwind v4.
- Hotel: agrega `code`/`traceId` a sus errores, BFF con cookies HttpOnly, ESLint 9 y React Hook Form + zod en lo nuevo.
- Los tres: CI y `/health/ready`.
