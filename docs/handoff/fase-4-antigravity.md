# Encargo: Fase 4 (panel de superadmin `vet-admin.gaedet.com`)

Leer antes de empezar: `docs/plan-superadmin-y-web-publica.md`, `docs/handoff/fase-1-resultado.md`, `docs/handoff/fase-2-resultado.md`,
`docs/handoff/fase-3-5-resultado.md` (contratos de la API ya existentes), `docs/adr/0002-urls-por-producto-y-empresa.md`,
`veterinarysystemfront/DESIGN_STANDARDS.md`.
Referencia SOLO LECTURA: `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/frontend-admin/` (pantallas, flujo de login con
2FA, impersonación) y `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel/specs/modulo_14_superadmin.md`.

Reglas: no hacer commits, no tocar otros repositorios, no revertir cambios ajenos. Si el backend necesita un ajuste pequeño para el panel,
hacerlo con las convenciones de las fases anteriores y anotarlo en el resultado. NO cambiar contratos ya usados por `vet-public`.

## Qué construir: nueva app `vet-admin/` en la raíz del repositorio
1. Next.js 15 + React 19 + TypeScript + Tailwind 4 + lucide-react (mismas versiones que `vet-public/`). Mismo lenguaje visual que la app de
   la veterinaria (tema con modo oscuro, `DESIGN_STANDARDS.md`). Marca «Gaedet Vet · Administración». Español (Perú), soles.
2. API en el mismo host: `/api/platform/*` (ADR 0002). En desarrollo, `rewrites` de `/api/:path*` a `API_PROXY_URL`
   (`http://localhost:8085` por omisión). Puerto de desarrollo 3102. `Dockerfile` standalone como el de `vet-public`.
3. Sesión: token del superadmin en una cookie httpOnly, NO en `localStorage`. Para eso, rutas propias de Next (`/api/session/login`,
   `/api/session/logout`) que llaman al backend y fijan la cookie; el resto de llamadas pasan por un proxy de Next que agrega el
   `Authorization` desde la cookie. `middleware.ts` protege todo salvo `/login`. Ante 401 (incluido `session_revoked`) → `/login`.
4. Login con correo y contraseña; si responde `two_factor_required`, segundo paso con el código de 6 dígitos. Mensajes para 429.
5. Pantallas (según el rol: SUPPORT no ve ni puede usar lo que es solo de OWNER; el backend igual lo exige):
   - **Resumen**: totales por estado, nuevas del mes, MRR, por plan, pruebas que vencen en 7 días, altas de los últimos 30 días (gráfico simple),
     últimas altas.
   - **Clínicas**: lista con búsqueda, filtro por estado, orden y paginado; alta manual. **Detalle**: datos y edición (nombre, RUC, contacto,
     notas internas), estado con suspender (con motivo) y reactivar, extender prueba, cerrar sesiones, usuarios con habilitar/deshabilitar,
     sucursales, lo contratado (módulos, límites, uso) con ajuste manual, historial de suscripciones, pagos, activación manual,
     auditoría de esa clínica e **impersonar** (pide motivo; abre en otra pestaña
     `NEXT_PUBLIC_APP_URL/<slug>/login#impersonate=<token>`, en local `http://localhost:3100`).
   - **Planes y módulos**: plan base y catálogo (crear, editar, activar/retirar), con edición de tramos/niveles según el modelo de precio.
   - **Pagos**: lista global con filtros y reembolso (con confirmación propia en la página, NUNCA `window.confirm`/`alert`).
   - **Auditoría**: lista con filtros (acción, actor, clínica, fechas) y detalle del JSON.
   - **Equipo** (solo OWNER): miembros, crear, cambiar rol, habilitar/deshabilitar, restablecer contraseña, quitar 2FA.
   - **Mi cuenta**: datos y 2FA (activar mostrando el QR del `otpauth://` y la clave, confirmar con código; desactivar con código).
   - **Sistema**: versión, entorno, BD, migraciones por clínica, última ejecución del job y botón para ejecutarlo (OWNER).
6. En la app de las clínicas (`veterinarysystemfront/`), solo esto: soportar `#impersonate=<token>` en `/<clínica>/login`: guardar el token con
   `setSessionToken` (`src/services/session.ts`), limpiar el fragmento de la URL, mostrar un aviso persistente «Sesión de soporte» en el
   panel mientras el token tenga el claim `impersonated_by`, y entrar al panel.
7. Verificar: `npm run build` y `npm run lint` sin errores en `vet-admin/` y en `veterinarysystemfront/`; levantar `vet-admin` en 3102 y
   comprobar con curl el login (con y sin 2FA, usando un miembro de prueba que luego se borra o deshabilita), que las páginas protegidas
   redirigen sin sesión y que cada pantalla carga datos reales a través del proxy. Credenciales: `super@vet.local` /
   `superadmin-dev-1234`. No dejar `coryvet` ni `patitas` cambiadas.

## Al terminar
- Marcar la fase 4 como hecha en el plan y escribir `docs/handoff/fase-4-resultado.md` (archivos, pantallas, ajustes de backend, pruebas,
  pendientes). Dejar el servidor de desarrollo de `vet-admin` APAGADO al terminar.
