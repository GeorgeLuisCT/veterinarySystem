# Autorización: permisos, roles editables y mapa de endpoints

ADR 0003 §6. Quién puede hacer qué en la API de la veterinaria, y cómo se refleja en la pantalla.

## Piezas

| Pieza | Dónde | Qué hace |
|---|---|---|
| Catálogo de permisos | `backend/src/VetSaas/Shared/Infrastructure/Security/Permissions.cs` (`Permissions`) | Códigos `modulo.accion` (`sales.manage`, `audit.view`…) con grupo y texto para la pantalla. Es la única lista. |
| Roles semilla | mismo archivo (`SystemRoles`) | Los 10 roles del antiguo enum `RoleName` (`ROLE_ADMIN`, `ROLE_CASHIER`…) con los permisos que reproducen lo que cada uno podía hacer. |
| Roles de la clínica | tabla `roles` de cada schema (`code`, `name`, `description`, `is_system`, `permissions text[]`) | Editables desde **Configuración → Roles y permisos**. Los propios tienen código `ROLE_X_<NOMBRE>`. |
| Mapa de endpoints | `Security/EndpointAccessMap.cs` | Cada ruta `"MÉTODO /patrón"` es `Public`, `Platform`, `Authenticated` o `Need(permiso…)` (basta uno). |
| Filtro común | `Security/EndpointAccessGuard.cs` (`Enforce`, llamado desde `TenantMiddleware`) | Aplica el mapa a cada petición: 401 sin sesión, 403 `FORBIDDEN` sin el permiso, 403 a un token de plataforma en rutas de clínica. |
| Verificación de arranque | `EndpointAccessGuard.Verify` y `FeatureGateGuard.Verify` (al final de `Program.cs`) | **La API no arranca** si una ruta no está en el mapa, si el mapa nombra una ruta que no existe, si usa un permiso que no está en el catálogo o si una ruta de plataforma no tiene política. Igual con `FeatureGateMap` (módulos del plan). |

## Permisos efectivos

- Unión de los permisos de los roles del usuario (`RolePermissions.Effective`). El administrador (`ROLE_ADMIN`) tiene **siempre todos**
  y no se edita (evita que una clínica se quede sin acceso); tampoco se puede quitar el último administrador activo.
- Viajan en el JWT (claim `permissions`, separado por comas) y en `GET /api/auth/me` (`permissions: string[]`). Un cambio de permisos
  o de roles vale **desde el siguiente token** (renovación ≤ 15 min o nuevo login); la desactivación de un usuario sigue siendo inmediata.
- La impersonación del soporte genera el token con los permisos efectivos del usuario suplantado.

## Frontend

- `veterinarysystemfront/src/config/permissions.ts`: constantes `PERM`, `need(...)`, `hasAny(...)` y `usePermissions()`.
- El menú (`config/navigation.ts`), el inicio, las tarjetas de Configuración (`config/settings.ts`), preferencias, catálogos y el
  selector «todas las sucursales» se muestran según permisos, nunca por nombre de rol. Ocultar no protege: la API decide.
- Consecuencia: un rol ve en el menú todo lo que la API le deja usar. Si una clínica quiere que el cajero no vea la agenda, le quita
  `appointments.view` a su rol.

## Agregar un endpoint

1. Mapear la ruta en su módulo.
2. Clasificarla en `EndpointAccessMap.Rules` con la clave exacta `"MÉTODO /patrón"` (sin barra final; `*` si acepta cualquier método).
3. Si es de negocio, `Need(P.<Permiso>)`. Si el permiso no existe, declararlo en `Permissions` (y en `All`), decidir qué roles semilla
   lo traen y agregarlo a `PERM` del frontend.
4. Si el módulo es vendible, cubrirlo en `FeatureGateMap`.
5. `./build.sh test`: `PermissionsTests` recorre todas las rutas (sin sesión → 401; rol sin permisos → 403 en cada ruta con permiso).

## Diferencias deliberadas con las reglas por rol anteriores

- `GET /api/employees/by-roles` ahora lo puede usar cualquiera con `employees.view` (antes solo algunos roles; todos podían ya listar
  empleados por otra ruta).
- Escribir categorías de productos pide `inventory.manage` (antes bastaba haber iniciado sesión); borrarlas en duro, `inventory.delete`.
- Todo lo demás reproduce exactamente lo que cada rol podía hacer (comparado ruta por ruta con el volcado de las reglas viejas).

## Proxy

`nginx/nginx.conf`: en `vet-app` las rutas `/api/auth/*` y `/api/platform/*` responden 404; el login y la renovación pasan por el BFF
de Next (`/<clínica>/api/auth/*`) que llama al backend por la red interna. En `vet-admin` todo el host va al panel (su BFF), sin ninguna
ruta del backend abierta. En `vet.gaedet.com` solo `/api/public/*` llega al backend.
