# Zona horaria por sucursal

ADR 0003 §5. «Hoy», «ahora», el día y el mes de una clínica se calculan en la **zona horaria de la sucursal**, nunca con la hora del
servidor ni con UTC.

## Dónde vive

- `branches.time_zone` (IANA, por defecto `America/Lima`), editable en **Configuración → Sucursales** o `PUT /api/branches/{id}`
  (permiso `branches.manage`; se valida que la zona exista y el cambio queda en el registro de actividad).
- `App:TimeZone` (por defecto `America/Lima`): zona cuando no hay sucursal (sesión sin sucursal elegida, portal público).

## Backend: `IBranchClock`

`Shared/Infrastructure/Time/BranchClock.cs`, inyectable (con `TimeProvider`, así las pruebas fijan la hora):

| Miembro | Uso |
|---|---|
| `NowIn(branchId)` / `TodayIn(branchId)` | Hora de pared y día de una sucursal concreta (la de la venta, la caja, el lote…). |
| `Now` / `Today` | Los de la sucursal de la sesión. |
| `ToUtc(local, branchId)` | Instante UTC de una hora de pared (p. ej. el inicio de un día para filtrar una columna `timestamptz`). |
| `UtcNow` | Instante actual: **lo que se guarda** en cualquier columna `timestamptz`. |
| `ToLocal(utc, branchId)` / `DayOf(utc, branchId)` | Hora de pared / día de la sucursal de un instante guardado. |
| `DayStartUtc(día, branchId)` | Inicio del día local en UTC (filtros «desde/hasta» por día). |
| `AsUtc(valor)` | Normaliza un `DateTime` recibido (sin zona = hora de la sucursal de la sesión). |

La zona de cada sucursal se lee de la base con caché de 5 minutos (`DbBranchTimeZoneSource`); al editar la sucursal se invalida.

Ya lo usan: ventas y cobros, caja, tesorería y cuentas por pagar, inventario (movimientos, compras, transferencias, kardex y
**vencimiento de lotes**), agenda y recepción, recordatorios, historia clínica, hospitalización, laboratorio, peluquería, cirugía,
trabajo de campo, reportes (incluida la edad de los pacientes, antes con `CURRENT_DATE` del servidor), preferencias y el portal público
(la cita pedida se valida contra la hora de la sede elegida).

`IClock` queda solo para la plataforma (suscripciones, sesiones, tokens), que trabaja en UTC.

**Regla**: para «hoy» o «ahora» de una clínica, `IBranchClock`. Prohibido `DateTime.Now`, `DateTime.Today`, `DateTime.UtcNow.Date`
y `CURRENT_DATE`/`now()` de SQL en lógica de negocio.

## Cómo se guardan las fechas

- **Instantes** (citas, ventas, cobros, movimientos, auditoría…): `timestamptz` en **UTC** en todas las tablas (ADR 0003 §5, fase 3,
  diciembre 2026; las migraciones se rehicieron desde cero, sin migrar datos). **Fechas de calendario** (nacimiento, vencimiento de
  lote, fecha de una factura): `date`, sin zona.
- **Salida**: la API escribe cada instante con `Z` (`2026-12-22T15:30:00Z`).
- **Entrada** (`Instants` en `Shared/Infrastructure/Json/JsonSetup.cs`): un valor con `Z` u offset se convierte a UTC; uno **sin zona**
  es la hora de pared de la **sucursal de la sesión** (sin sesión, como en el portal público, `App:TimeZone`). Así la pantalla sigue
  enviando `2026-12-22T10:30:00` y en la base queda `15:30Z` en Lima. Los filtros por fecha de la URL pasan por `IBranchClock.AsUtc`.
- **Filtros por día**: `DayStartUtc(día, sucursal)` da el inicio del día local en UTC; el rango es `[inicio, inicio del día siguiente)`.
  `DayOf(instante, sucursal)` y `ToLocal(...)` llevan un instante a día/hora de la sucursal (mensajes, historia clínica).
- **Reportes** (SQL a mano): agrupan por día con `ReportSql.Day("col")` = `DATE(col AT TIME ZONE @reportTz)`, con la zona de la
  sucursal de la sesión (o la por defecto si la sesión ve todas las sucursales).
- **Portal público** (`POST /api/public/appointments/request`): `preferredDateTime` llega como texto y el servicio lo interpreta en la zona de la **sede elegida** (`Instants.ParseToUtc` con `IBranchClock.ToUtc(hora, sede)`), no en la de Lima; con `Z` u offset se respeta el instante. «No sea pasada» se comprueba con esa misma zona.

## Frontend

- `services/api.tsx` pasa cada instante con zona de la respuesta a **hora de pared de la sucursal de la sesión**, sin zona
  (`lib/instants.ts`; la zona la fija `UserProvider` con `selectedBranch.timeZone`). El resto del código trabaja como antes: muestra la
  hora tal cual y envía la hora de pared sin zona, que el backend interpreta en esa misma sucursal. Las fechas `YYYY-MM-DD` no se tocan.
- **Una sola utilidad de fechas**: `src/lib/dates.ts` (`wallNow`, `todayKey`, `zonedNow`, `lastDaysRange`, `dayKey`, `wallDateTime`, `toWallSeconds`). Prohibido `new Date().toISOString().slice(...)`, `new Date()` como «hoy» y `toISOString()` para elegir un día: dan el día en UTC o el del navegador (a las 22:00 en Lima ya es mañana en UTC). Un `Date` «de pared» tiene como campos locales los de la sucursal, así que sirve para date-fns y los calendarios. Los reportes envían días (`YYYY-MM-DD`), no instantes. Pruebas: `src/lib/dates.test.ts` (`npm test`), con el borde de medianoche.
- `vet-admin` (plataforma, sin sucursal) muestra los instantes en `America/Lima` y las fechas de calendario tal cual.

## Pruebas

`backend/src/VetSaas.Tests/IdsAndDatesTests.cs`: ida y vuelta en UTC (sin zona → hora de Lima; con offset; con la sucursal en Madrid), sin columnas `timestamp without time zone` ni ids numéricos en la base. `backend/src/VetSaas.Tests/BranchClockTests.cs`: 04:59 UTC del 20 es todavía el 19 en Lima (y ya el 20 en Madrid); 05:00 UTC cambia el
día; cambio de mes y año por sucursal; zona inválida o sin sucursal → `America/Lima`; conversión a UTC del inicio del día.
