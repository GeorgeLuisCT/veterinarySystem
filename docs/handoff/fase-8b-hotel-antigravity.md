# Encargo: Fase 8b (hotel: URLs según el ADR 0002)

Repositorio donde se trabaja: `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel`, rama actual **`dev/claude-tenancy`**
(tiene los últimos commits; NO cambiar de rama). Hay archivos sin seguimiento (`qa/`, `req/`, `.workbench/`, `.claude/...`,
`backend/tools/__pycache__/`): no tocarlos, no borrarlos y no incluirlos en los commits (usar `git add` con rutas concretas).

Leer antes: su `CLAUDE.md` (ojo: menciona la ruta `/home/george/dev/gaedet-hotel`; aquí el repositorio está en la ruta de arriba; los
archivos de `backend/src/` pueden ser de root: editarlos con Docker como indica, y al terminar devolverlos al usuario 1000 con
`docker run --rm -v <repo>:/b alpine chown -R 1000:1000 /b/backend /b/frontend /b/frontend-admin /b/frontend-public`), `specs/hotel_saas_consolidado.md`
(tenancy, demo, despliegue), `docs/despliegue.md` y el ADR
`/home/george/Desktop/SoftwareProyects/VeterinarySystem/veterinarySystem/docs/adr/0002-urls-por-producto-y-empresa.md`.

Referencias SOLO LECTURA (no modificar esos repositorios):
- Veterinaria: `/home/george/Desktop/SoftwareProyects/VeterinarySystem/veterinarySystem/veterinarysystemfront/src/` (`app/[empresa]/`,
  `lib/navigation.ts`, `lib/tenant-link.tsx`, `services/tenant.ts`, `services/session.ts`, `middleware.ts`) y su `nginx/nginx.conf`.
- Ferretería, ya migrada: `/home/george/Desktop/SoftwareProyects/GaedetHardwareStore/gaedet-hardware-store` (commits `6c325bc`..`7c7b71e`,
  y `docs/handoff/fase-8a-ferreteria-resultado.md` en el repo de la veterinaria): mismo patrón de `X-Tenant`, reservados, cookie por ruta.

Reglas: no hacer push, no tocar otros repositorios, NO desplegar ni correr `deploy.sh` (solo archivos). Commits pequeños en
`dev/claude-tenancy`, uno por bloque, en español al estilo del repositorio.

## Objetivo (tabla del ADR 0002)
| Host | Contenido | `/api` que expone |
|---|---|---|
| `hotel.gaedet.com` | `frontend-public` | solo lo público de plataforma (planes, registro) |
| `hotel-app.gaedet.com/<hotel>/...` | `frontend` (la app) y lo público de cada hotel | todo salvo superadmin |
| `hotel-admin.gaedet.com` | `frontend-admin` | solo superadmin |
| demo | `hotel-app.gaedet.com/demo` (empresa `demo`) | — |

Hoy existen hosts de segundo nivel (`app.hotel…`, `api.hotel…`, `admin.hotel…`, `demo.hotel…`) que Cloudflare gratis no cubre, y algunos
de primer nivel por hotel (p. ej. `hotel-sol.gaedet.com`, `hotel-friendly-aqp.gaedet.com`). Todo eso pasa al esquema de la tabla.

## Qué hacer
1. **Investigar primero** cómo se resuelve hoy el hotel (backend: middleware de tenancy, claims del JWT; frontends: host/subdominio,
   cookies, login, impersonación del superadmin; `nginx/`, `docker-compose*.yml`, `deploy/`, `deploy.sh`, cómo funciona la demo) y anotarlo
   en el resultado antes de cambiar.
2. **Backend**: empresa por cabecera `X-Tenant`; con sesión manda el JWT y si no coincide → 403 con código `tenant_mismatch` (al estilo de
   sus errores); nombres reservados del ADR rechazados al crear hotel (`demo` solo para la demostración, creada por seed interno); login con
   mensaje genérico; límite de intentos si no existe. Pruebas xUnit.
3. **`frontend`**: hotel como primer segmento (`/<hotel>/login`, `/<hotel>/...`), envoltorios de navegación como en la veterinaria, raíz `/`
   con «código de tu hotel», 404 con reservados (salvo `demo`, que es una empresa real), cookie de sesión con `Path=/<hotel>`, el login no
   pide la empresa, impersonación del superadmin hacia `/<hotel>/...`. La demo: entrar a `hotel-app.gaedet.com/demo` (adaptar lo que hoy
   haga `demo.hotel…`).
4. **`frontend-admin`** y **`frontend-public`**: `/api` en su mismo origen; enlaces a la app con las URLs nuevas, configurables por entorno.
5. **Despliegue (solo archivos)**: nginx con los tres hosts fijos de un nivel, `/api/*` al backend en cada host filtrando según la tabla,
   sin comodines; 301 desde los hosts viejos de un nivel que se puedan mantener (`hotel-sol` → `hotel-app.gaedet.com/<su slug>`, etc.;
   los de segundo nivel no tienen certificado, anotarlo); CORS sin comodines; compose y `.env.example` con las variables nuevas.
6. Copiar el ADR tal cual al repositorio (`docs/adr/0002-urls-por-producto-y-empresa.md` o donde estén sus ADR) y actualizar `README.md`,
   `docs/despliegue.md` y los specs donde hablen de los hosts viejos.
7. **Verificar**: build y pruebas del backend con Docker; `npm run build` y `npm run lint` en los tres frontends (si hay errores de lint
   preexistentes en archivos no tocados, listarlos sin arreglarlos). En local con curl: login por ruta, `X-Tenant` distinto → 403, reservado
   → 404, `/demo` funciona, superadmin solo en su host. Dejar apagado lo que se levante y los archivos con dueño 1000.

## Al terminar
Escribir `/home/george/Desktop/SoftwareProyects/VeterinarySystem/veterinarySystem/docs/handoff/fase-8b-hotel-resultado.md`
(lo encontrado, archivos, commits, pruebas, redirecciones que no se pudieron mantener, pendientes).
