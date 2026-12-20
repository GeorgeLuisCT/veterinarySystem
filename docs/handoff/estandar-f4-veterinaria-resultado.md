# Estandarización fase 4 en la veterinaria: frontend al estándar y pendientes de la fase 3

ADR 0003 §5 y §9. Rama `feat/dotnet-backend`, sin push. Sin usuarios reales, así que no hay migración de datos.

## Decisiones

1. **`veterinarysystemfront` en Next 15.5 y React 19** (`next ^15.5.14`, `react`/`react-dom ^19.2.4`, `eslint-config-next ^15.5.14`, igual que `vet-admin`). Next 16 no se tocó.
   - Lo único que rompió fue `react-day-picker` 8 (declara React ≤ 18): se subió a 9 y se reescribió `components/ui/calendar.tsx` con los nombres de clases y `Chevron` de la v9. Los 11 filtros por rango siguen usando `DateRange` sin cambios.
   - `params`/`cookies`/`headers` ya eran asíncronos (Next 15.2), `forwardRef` sigue funcionando y Radix, recharts y react-hook-form ya admitían React 19: `tsc` sin errores y `next build` correcto sin más cambios.
   - `npm run lint` pasa a `eslint .` (la app ya tenía configuración plana; se agregaron `ignores` para `.next`, `public` y los `*.config.js`).
2. **ESLint 9 con configuración plana en `vet-admin` y `vet-public`**: `eslint.config.mjs` con `FlatCompat` (`next/core-web-vitals` + `next/typescript`, mismas reglas que el `.eslintrc.json` que se borró), `"lint": "eslint ."`. El CI no cambia: ya llamaba a `npm run lint`. Se agregó el paso `npm test` solo para la app de las clínicas.
3. **Fechas en la zona de la sucursal**: nueva utilidad única `src/lib/dates.ts` (`wallNow`, `todayKey`, `wallNowMinutes`, `zonedNow`, `lastDaysRange`, `dayKey`, `wallDateTime`, `toWallSeconds`, `parseWall`) sobre `lib/instants.ts` (la zona la fija `UserProvider`).
   - Reemplazos: los `toISOString().slice(0, 16|19)` (visitas, asignar tarea, medicación, plantilla de receta) y los `new Date().toISOString()` de «ahora» (peluquería, quirófano, hospitalización, solicitud de laboratorio) ahora usan `wallNow()`. Se revisaron los 23 usos de `toISOString()` de la fase 3: quedan solo `key={day.toISOString()}` del calendario (claves de React, no días).
   - **«Hoy» del navegador**: ~30 archivos que usaban `new Date()` como hoy/ahora (filtros por defecto, tarjetas con cronómetro, formularios con hora actual, caja, finanzas) pasan a `zonedNow()`, un `Date` «de pared» cuyos campos locales son los de la sucursal. Los rangos por defecto (`subDays(new Date(), 30)`) estaban a nivel de módulo (se evaluaban una vez al cargar el bundle, antes de conocer la zona y con el día pegado): ahora son funciones (`lastDaysRange`).
   - **Reportes** (página y servicio GraphQL): enviaban `toISOString()` del día elegido; ahora envían `YYYY-MM-DD`, que el backend ya interpretaba como día completo de la zona del reporte.
   - **Error real corregido**: `pos/_utils/date.ts` agregaba `Z` a la hora de pared de un pago (la API ya la entrega sin zona), corriendo el pago 5 h; ahora envía la hora de pared y el backend la interpreta en la sucursal. El esquema zod `optionalIsoDateTime` acepta hora local y offset (`datetime({ local: true, offset: true })`). Egresos/transferencias de finanzas enviaban `new Date(valor).toISOString()` (hora del navegador); ahora `toWallSeconds`.
   - **No cambiado a propósito**: `toLocaleDateString()` y `format(...)` para mostrar, `getFullYear()` de los pies de página y los `Date` que son «otro día» (nacimiento, vencimientos), que ya eran fechas de calendario.
4. **Portal público**: `PublicAppointmentRequest.PreferredDateTime` pasa de `DateTime?` a `string?`. El convertidor JSON global no conoce la sede (no hay sesión), así que la hora sin zona se interpretaba en `America/Lima`. Ahora `PublicPortalService` la convierte con `IBranchClock.ToUtc(hora, sede elegida)` (`Instants.ParseToUtc(texto, conversor)`, nueva sobrecarga); con `Z`/offset se respeta el instante. La comprobación «no sea pasada» pasó del validador al servicio, que ya conoce la sede. El JSON que envía el portal no cambia.
5. **«Todas las sucursales»**:
   - Regla aplicada: el selector la muestra solo si el usuario tiene el permiso de antes **y** más de una sucursal **y** la ruta actual está en `config/consolidated-views.ts` (listados cuyo backend acepta «sin sucursal»: historial de ventas, historial de caja, personal, productos, kardex, laboratorio, reportes). No se agregó ninguna vista consolidada.
   - Backend: `POST /auth/select-branch` con `branchId` nulo o UUID nulo antes daba siempre 403, así que la opción nunca funcionó. Ahora la acepta **solo con más de una sucursal activa** y deja una sesión sin sucursal (la misma que ya tiene quien entra con varias antes de elegir; `/auth/me` la nombra «Todas las sucursales»); con una sola, sigue 403.
   - Si se está en «Todas» y se navega a una pantalla que exige sucursal, el selector vuelve solo a la primera sede y avisa con un aviso (`sonner`).

## Archivos principales

- Backend: `Modules/PublicPortal/PublicPortalModule.cs`, `Shared/Infrastructure/Json/JsonSetup.cs`, `Modules/Users/Application/AuthService.cs`; pruebas `PublicPortalTimeZoneTests.cs` y `AllBranchesSelectionTests.cs`.
- App: `package.json`/`package-lock.json`, `eslint.config.mjs`, `vitest.config.mts`, `src/lib/dates.ts` (+ `.test.ts`), `src/config/consolidated-views.ts` (+ `.test.ts`), `src/components/team-switcher.tsx`, `src/components/ui/calendar.tsx`, `pos/_utils/date.ts`, `pos/_types/sale-request.ts`, ~45 pantallas con `zonedNow`/`wallNow`.
- `vet-admin` y `vet-public`: `eslint.config.mjs`, `package.json`, lock; se borró `.eslintrc.json`.
- CI: paso `npm test` de la app. Docs: `CLAUDE.md`, `README.md`, `veterinarysystemfront/README.md`, `docs/zona-horaria.md`, `docs/autenticacion.md`.

## Commits

- `63d233b` feat(app): Next 15.5 y React 19; calendario con react-day-picker 9 y lint con eslint .
- `f91bad8` chore(admin,public): ESLint 9 con configuración plana
- `6cb3731` fix(app): fechas de hoy y ahora en la zona de la sucursal, con utilidad única y pruebas del borde de medianoche
- `8da775d` fix(portal): la cita pedida desde el portal se interpreta en la zona de la sede elegida
- `cca0d15` feat(app): «Todas las sucursales» solo con más de una sede y en pantallas que la admiten
- docs (Next 15.5, fechas, portal, selector) y este documento, en los commits siguientes.

## Verificación (cifras reales)

- **Backend**: build 0 advertencias de compilación del proyecto principal y 0 errores; `./build.sh test` **88/88** en 31 s (fase 3: 84; +2 del portal, +2 de «Todas las sucursales»).
  - Portal: sede en Madrid, `2027-07-01T10:00:00` → `08:00:00Z`; la misma hora con la sede en Lima → `15:00:00Z`; con `-03:00` → `13:00:00Z`; una hora de pared de Madrid de hace 3 h se rechaza (leída como Lima habría sido futura).
  - Select-branch: una sola sucursal → 403; con dos → pasa a «Todas» (`/auth/me` nombra «Todas las sucursales», id nulo) y vuelve a una sede.
- **Frontends**, en copias aparte con `npm ci` limpio:
  - `veterinarysystemfront`: `tsc` 0 líneas, lint 0 errores (75 avisos preexistentes, igual que antes), `npm test` **13/13** (vitest: 10 de `dates` —borde 23:30 Lima con UTC ya en el día siguiente, 04:59:59Z vs 05:00:00Z, Madrid y Los Ángeles, fin de año, rangos— y 3 de las rutas consolidadas), `next build` correcto.
  - `vet-admin` y `vet-public`: `tsc` 0, `eslint .` sin avisos ni errores, `next build` correcto.
- **Venta en vivo** (`vet_pg_dev` + API en contenedor propio, puerto 8085, clínica `coryvet`): categoría, proveedor (RUC válido, tipo `COMPANY`) y producto con modo de venta; compra de 10 unidades (stock 10; `2026-12-19T22:00:00` → `2026-12-20T03:00:00Z`); caja abierta con 50; venta finalizada de 2 unidades × 100 pagadas en efectivo con `paidAt` sin zona `22:36:00`.
  - Fechas con `Z` (`createdAt` `…03:35:08Z`, `paidAt` `2026-12-20T03:36:00Z`); todos los ids UUID v7.
  - Auditoría: evento `sale.finalized` («Registró y cerró la venta … por 200.00») en `audit_logs`, con `cash.opened` y `payable.created` antes.
  - Caja: `totalSales` 200, `totalCashSales` 200, `calculatedClosingAmount` **250** (= 50 + 200); stock del producto 10 → **8**.
  - `select-branch` con el UUID nulo para el admin (una sola sucursal) → 403.
  - Estado final: se hizo `pg_dump` antes y se restauró después (0 ventas, 0 productos, la clínica y el superadmin de las semillas); API y `vet_pg_dev` detenidos, `vet_web_dev` no se tocó como contenedor.

## No verificado / a tener en cuenta

- **Incidente**: al agregar `vitest` corrí por error un `npm i` dentro de `veterinarysystemfront/` (la carpeta que `vet_web_dev` tiene montada en `/app`) en vez de en la copia. Su `node_modules` (ignorado por git) quedó con las versiones nuevas (Next 15.5.31, React 19.3, vitest). No se tocó el contenedor ni nada más, pero si el servidor de desarrollo de `vet_web_dev` falla, hay que reiniciarlo o reinstalar ahí.
- **Navegador**: no se revisó a mano. Falta mirar el calendario de los filtros por rango (clases de react-day-picker 9), el selector de sucursal en las rutas consolidadas y el aviso de vuelta a la primera sede, y que las tarjetas con cronómetro (consultorio, peluquería, quirófano, laboratorio) sigan contando bien con `zonedNow()`.
- Con el navegador en una zona distinta de la sucursal no se probó de punta a punta; la lógica está cubierta con pruebas unitarias de `lib/dates`.
- **Seguridad del consolidado**: `select-branch` «Todas» solo exige tener más de una sucursal activa; el permiso (`settingsBranch`/`branchesManage`) lo exige el frontend, como antes. Los listados toman la sucursal del parámetro de la petición, no de la sesión. Si se quiere impedir que un usuario con sedes limitadas vea todas, hay que filtrar por sus sucursales asignadas en esos servicios (no se hizo: es alcance nuevo).
- Los `toISOString()` que quedan son claves de React del calendario. `toLocaleDateString()` para mostrar sigue usando la zona del navegador.
