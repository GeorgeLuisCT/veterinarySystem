# ADR 0002: URLs por producto y empresa en gaedet.com (veterinaria, ferretería y hotel)

- **Estado:** aceptada
- **Fecha:** 2026-11-29
- **Alcance:** común a los tres productos SaaS de Gaedet (veterinaria, ferretería y hotel). Este mismo documento se copia en
  cada repositorio y se mantiene igual en los tres.

## Contexto

Los tres productos son multiempresa (un schema de PostgreSQL por empresa, ADR 0001) y comparten el dominio `gaedet.com`,
protegido por Cloudflare en el plan gratuito. Ese plan tiene dos límites:

- **El certificado universal solo cubre un nivel:** `*.gaedet.com`. Un host como `coryvet.vet.gaedet.com` o
  `app.hotel.gaedet.com` no tiene certificado en el borde de Cloudflare. Para cubrirlo habría que pagar Advanced
  Certificate Manager, o poner el host en nube gris y perder la protección (DDoS/WAF, IP del servidor oculta).
- **No se compran más dominios.**

Hasta ahora cada producto lo resolvía a su manera, y de formas que chocan entre sí:
- la ferretería: empresa en subdominio de primer nivel, con un comodín `*.gaedet.com` que acapara todo el dominio;
- el hotel: hosts de segundo nivel (`app.hotel.gaedet.com`, `api.hotel…`, `admin.hotel…`, `demo.hotel…`), que Cloudflare
  no cubre;
- la veterinaria: `?empresa=` en la URL o un campo «Empresa» en el login.

## Decisión

### 1. Tres hosts fijos de un solo nivel por producto

| Host | Contenido | Qué expone en `/api` |
|---|---|---|
| `<producto>.gaedet.com` | Sitio comercial (qué es, precios, registro, contacto) | Solo `/api/public/*` (planes, registro) |
| `<producto>-app.gaedet.com/<empresa>/...` | App de las empresas, más el portal o la tienda pública de cada empresa | Todo, salvo lo de plataforma/superadmin |
| `<producto>-admin.gaedet.com` | Panel del superadministrador | Solo `/api/platform/*` o `/api/admin/*` |

Nombres concretos:

| | Comercial | App | Superadmin | Otros |
|---|---|---|---|---|
| Veterinaria | `vet.gaedet.com` | `vet-app.gaedet.com/<clínica>` | `vet-admin.gaedet.com` | |
| Ferretería | `ferreteria.gaedet.com` | `ferreteria-app.gaedet.com/<ferretería>` | `ferreteria-admin.gaedet.com` | `ferreteria-tienda.gaedet.com/<ferretería>` (tienda en línea) |
| Hotel | `hotel.gaedet.com` | `hotel-app.gaedet.com/<hotel>` | `hotel-admin.gaedet.com` | demo: `hotel-app.gaedet.com/demo` |

- **No hay host de API aparte.** El proxy (Caddy/Nginx) manda `/api/*` al backend en cada host y filtra qué rutas expone
  según la tabla. Cada frontend llama a su mismo origen: no hace falta CORS y las cookies funcionan sin `SameSite=None`.
- **DNS en Cloudflare:** registros fijos por producto, en nube naranja y sin comodín. Crear una empresa no toca DNS ni
  certificados.

### 2. La empresa es el primer segmento de la ruta

- En los hosts `-app` (y `-tienda`), `/<empresa>` es el portal o la tienda pública, `/<empresa>/login` el login y
  `/<empresa>/...` el resto de la app. La raíz `/` permite escribir el código una vez y lleva a `/<empresa>/login`.
- El usuario nunca escribe la empresa en el formulario de login: la toma la URL.
- El frontend envía la empresa de la URL en la cabecera **`X-Tenant`** en todas las peticiones.
- **Nombres reservados:** ninguna empresa puede llamarse `api`, `app`, `admin`, `login`, `logout`, `registro`, `signup`,
  `dashboard`, `landing`, `static`, `public`, `assets`, `images`, `favicon`, `robots`, `sitemap`, `www`, `demo`, `soporte`,
  `help` ni `status`. El backend los rechaza al crear la empresa y el frontend responde 404 si se usan como primer
  segmento. `demo` queda para la empresa de demostración de cada producto.

### 3. Seguridad: la URL no es un secreto, el backend no confía en ella

Que el nombre de una empresa se pueda adivinar no es un riesgo: con subdominios también se adivina. Lo que protege es:

1. **Con sesión manda el JWT.** La empresa se toma del claim `tenant` del token. Si la cabecera `X-Tenant` (la URL) no
   coincide, el backend responde **403** y el frontend lleva a `/<empresa>/login`. Así nunca se muestran datos de una
   empresa bajo el nombre de otra.
2. **La cookie de sesión va limitada a la ruta de la empresa** (`Path=/<empresa>`). Una sesión de `coryvet` no viaja a
   `/patitas`, y un usuario puede tener abierta una sesión por empresa a la vez.
3. **El login no revela qué empresas existen:** da el mismo mensaje si la empresa no existe o si la contraseña está mal.
4. **El login tiene límite de intentos por IP y por usuario de cada empresa.** El portal público, por IP y por documento.
5. **El superadmin vive en otro origen** (`-admin`). Un XSS en la app de una empresa no alcanza su sesión, y las rutas de
   plataforma no se exponen en el host de la app.

## Alternativas descartadas

| Opción | Por qué no |
|---|---|
| `<empresa>.<producto>.gaedet.com` | Segundo nivel: el certificado gratuito de Cloudflare no lo cubre. |
| `<empresa>.gaedet.com` (como estaba la ferretería) | Los productos compiten por el mismo espacio de nombres; el comodín de uno bloquea a los demás. |
| `<empresa>-<producto>.gaedet.com` | Funciona gratis, pero exige reglas regex en el proxy, nombres reservados por producto y URLs poco claras. |
| Advanced Certificate Manager (`*.<producto>.gaedet.com`) | Unos 10 USD al mes por algo que la ruta resuelve sin costo. |
| Nube gris + Let's Encrypt comodín | Pierde la protección de Cloudflare. |
| Un dominio por producto | Se decidió no comprar más dominios. |

A futuro, si una empresa quiere su propio dominio (`app.miclinica.pe`), Cloudflare for SaaS (100 dominios de clientes
gratis) encaja con este esquema sin cambiarlo.

## Consecuencias

- Cada producto migra sus URLs:
  - ferretería: quitar el comodín `*.gaedet.com`, mover la app y la tienda a ruta, y `ferreteria-api` → `/api` por host;
  - hotel: pasar los hosts de segundo nivel a los de la tabla, y la demo pasa a ser la empresa `demo`.
- Los enlaces antiguos dejan de funcionar; conviene redirigir los que estén publicados.
- En la veterinaria la app vive en `veterinarysystemfront/src/app/[empresa]/`. Los envoltorios de navegación
  (`src/lib/navigation.ts`, `src/lib/tenant-link.tsx`) anteponen la empresa a las rutas, así el código sigue escribiendo
  `/dashboard/...`.
