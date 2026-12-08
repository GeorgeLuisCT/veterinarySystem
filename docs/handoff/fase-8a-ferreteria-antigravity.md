# Encargo: Fase 8a (ferretería: URLs según el ADR 0002)

Repositorio donde se trabaja: `/home/george/Desktop/SoftwareProyects/GaedetHardwareStore/gaedet-hardware-store`, rama actual
`feat/dotnet-migration` (todo está commiteado; el último commit es un checkpoint). Leer antes: su `CLAUDE.md`, `specs/BACKEND.md` (sección de
multitenancy y seguridad), `specs/FRONTEND.md` y el ADR
`/home/george/Desktop/SoftwareProyects/VeterinarySystem/veterinarySystem/docs/adr/0002-urls-por-producto-y-empresa.md`.

Referencia de cómo quedó en la veterinaria (SOLO LECTURA, no modificar ese repositorio):
`/home/george/Desktop/SoftwareProyects/VeterinarySystem/veterinarySystem/veterinarysystemfront/src/` (`app/[empresa]/`, `lib/navigation.ts`,
`lib/tenant-link.tsx`, `services/tenant.ts`, `services/session.ts`, `middleware.ts`) y en el backend
`backend/src/VetSaas/Shared/Infrastructure/MultiTenancy/TenantRegistry.cs` (cabecera `X-Tenant`, 403 `tenant_mismatch`) y `TenantContext.cs`
(nombres reservados).

Reglas: no hacer push, no tocar otros repositorios salvo leer los indicados, respetar las reglas innegociables de su `CLAUDE.md`. Commits
pequeños en la rama actual, uno por bloque (backend, cada frontend, despliegue, docs), con mensajes en español al estilo del repositorio.

## Objetivo (tabla del ADR 0002)
| Host | Contenido | `/api` que expone |
|---|---|---|
| `ferreteria.gaedet.com` | `marketing-frontend` | solo `/api/public/*` de plataforma (planes, registro) |
| `ferreteria-app.gaedet.com/<ferretería>/...` | `frontend` (la app) | todo salvo plataforma/superadmin |
| `ferreteria-tienda.gaedet.com/<ferretería>/...` | `storefront-frontend` (tienda en línea) | solo lo público de la tienda |
| `ferreteria-admin.gaedet.com` | `admin-frontend` | solo las rutas de superadmin |

## Qué hacer
1. **Investigar primero** cómo se resuelve hoy la empresa: `frontend/lib/auth/subdomain.ts` (y su test), `lib/stores/auth.ts`,
   `app/api/auth/*`, `proxy.ts` de cada frontend, el `Caddyfile` y `docker-compose.prod.yml` de `deploy/`, y el middleware de tenancy del
   backend. Anotar en el resultado lo encontrado antes de cambiar.
2. **Backend**: la empresa llega en la cabecera `X-Tenant` (además de lo que ya acepte hoy, si algo depende del host, reemplazarlo). Con
   sesión manda el claim del JWT; si `X-Tenant` no coincide → 403 con el código de error del estilo del repositorio (`tenant_mismatch`).
   Nombres reservados del ADR rechazados al crear empresa (y `demo` reservado para la demostración). Login con mensaje genérico (no revelar
   si la empresa existe). Pruebas xUnit de esto.
3. **`frontend` (app)**: empresa como primer segmento de ruta (`/<ferretería>/login`, `/<ferretería>/...`), con envoltorios de navegación
   como en la veterinaria para no reescribir cada enlace; raíz `/` con selector «código de tu ferretería»; 404 con nombres reservados;
   cookie de sesión limitada a `Path=/<ferretería>`; quitar el campo de empresa del login si existe. Adaptar `subdomain.ts` → por ruta (y su
   test). Revisar el flujo de soporte/impersonación (`(auth)/support/enter`, `api/auth/support-exchange`) para que lleve a
   `/<ferretería>/...`.
4. **`storefront-frontend`**: la tienda de cada ferretería en `/<ferretería>/...` del host `ferreteria-tienda`.
5. **`admin-frontend`** y **`marketing-frontend`**: que llamen a `/api` en su mismo origen; los enlaces a la app y a la tienda usan las
   nuevas URLs (`ferreteria-app.gaedet.com/<slug>`), configurables por variables de entorno.
6. **Despliegue** (solo archivos, NO desplegar nada ni correr `deploy.sh`): `Caddyfile` con los cuatro hosts fijos, sin comodín
   `*.gaedet.com`, `/api/*` al backend en cada host filtrando qué rutas expone según la tabla, y redirecciones 301 desde las URLs viejas
   que sí se puedan mantener (p. ej. `ferreteria-api` y, si el certificado lo permite, `<empresa>.gaedet.com` → `ferreteria-app.gaedet.com/<empresa>`;
   si no se puede sin comodín, anotarlo). CORS sin comodines. `docker-compose.prod.yml` y `.env.example` con las variables nuevas.
7. Copiar el ADR tal cual a este repositorio (`specs/adr/0002-urls-por-producto-y-empresa.md` o donde estén sus decisiones) y actualizar
   `README.md` y `specs/FRONTEND.md`/`BACKEND.md` donde hablen de subdominios.
8. **Verificar**: `backend/build.sh build src/Ferreteria.Api` y `backend/build.sh test`; `npm run build` y `npm run lint` en los cuatro
   frontends. Si se puede levantar en local, comprobar con curl: login de una empresa por ruta, `X-Tenant` distinto al token → 403,
   nombre reservado → 404, y que la tienda carga por ruta. Dejar apagado lo que se haya levantado.

## Al terminar
Escribir `/home/george/Desktop/SoftwareProyects/VeterinarySystem/veterinarySystem/docs/handoff/fase-8a-ferreteria-resultado.md`
(lo encontrado, archivos, commits, pruebas, redirecciones que no se pudieron mantener, pendientes).
