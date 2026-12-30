# Correo transaccional

Implementa el ADR 0003 §3. Código en `backend/src/VetSaas/Modules/Notifications/`.

## Cómo funciona

1. Quien necesita mandar un correo llama a `IEmailSender.EnqueueAsync(db, kind, toEmail, toName, content, tenantSlug, ct)`. Solo
   **inserta una fila** en `platform.email_outbox` usando la conexión y la transacción del `DbContext` que se le pasa (sirve también desde
   el contexto de una clínica): si la operación se revierte, el correo no sale.
2. `EmailDispatcher` (servicio en segundo plano) toma los pendientes con `FOR UPDATE SKIP LOCKED` y los envía con el proveedor
   configurado. Se despierta al encolar (`EmailSignal`) y cada pocos segundos.
3. Reintentos con espera creciente: 30 s, 2 min, 10 min, 1 h, 4 h; tras 6 intentos queda `Dead`. Al quedar `Sent` o `Dead` se borra el
   cuerpo (el enlace de recuperación no queda guardado).

Tipos que existen hoy (`kind`): `password_reset` y `password_changed` (clínicas y superadmin). Plantillas en español en
`EmailTemplates.cs` (texto y HTML).

## Configuración

| Clave | Variable en `docker-compose.yml` | Uso |
|---|---|---|
| `Email:Provider` | `EMAIL_PROVIDER` | `Console` (solo Development/Testing: escribe el correo en el log), `Smtp` o `Resend` |
| `Email:From` | `EMAIL_FROM` | Remitente, p. ej. `Gaedet Vet <no-reply@vet.gaedet.com>` |
| `Email:Smtp:Host`, `Port`, `Security` (`starttls`/`ssl`/`none`), `User`, `Password` | `SMTP_*` | MailKit |
| `Email:Resend:ApiKey` | `RESEND_API_KEY` | API de Resend |
| `Email:DispatcherEnabled` | | `false` apaga el envío (las pruebas leen la bandeja) |
| `App:BaseUrl` | `APP_BASE_URL` | Enlaces de la app: `{base}/<clínica>/reset-password?token=…` |
| `App:AdminBaseUrl` | `ADMIN_BASE_URL` | Enlaces del panel: `{base}/reset-password?token=…` |

En Development, sin configurar nada: proveedor `Console`, `App:BaseUrl = http://localhost:3100`, `App:AdminBaseUrl = http://localhost:3102`.
En Production, sin `App:BaseUrl` / `App:AdminBaseUrl` no se genera el enlace (se registra un error y `forgot-password` igual responde 200), y `Console` fuera de Development/Testing no envía: el correo queda `Dead` con el motivo.

## Ver un correo en desarrollo

Con `Console`, el correo completo aparece en el log del backend como `[correo de desarrollo] password_reset → …`, con el enlace.

## Agregar un correo nuevo

1. Plantilla en `EmailTemplates.cs` (asunto, texto, HTML; en español).
2. Llamar a `EnqueueAsync` dentro de la misma transacción de la operación, con un `kind` descriptivo.
