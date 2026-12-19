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
| `UtcNow` | Instante actual (para columnas UTC como `audit_logs.occurred_at`). |

La zona de cada sucursal se lee de la base con caché de 5 minutos (`DbBranchTimeZoneSource`); al editar la sucursal se invalida.

Ya lo usan: ventas y cobros, caja, tesorería y cuentas por pagar, inventario (movimientos, compras, transferencias, kardex y
**vencimiento de lotes**), agenda y recepción, recordatorios, historia clínica, hospitalización, laboratorio, peluquería, cirugía,
trabajo de campo, reportes (incluida la edad de los pacientes, antes con `CURRENT_DATE` del servidor), preferencias y el portal público
(la cita pedida se valida contra la hora de la sede elegida).

`IClock` queda solo para la plataforma (suscripciones, sesiones, tokens), que trabaja en UTC.

**Regla**: para «hoy» o «ahora» de una clínica, `IBranchClock`. Prohibido `DateTime.Now`, `DateTime.Today`, `DateTime.UtcNow.Date`
y `CURRENT_DATE`/`now()` de SQL en lógica de negocio.

## Cómo se guardan las fechas

- Tablas de negocio existentes: `timestamp without time zone` con la **hora de pared de su sucursal** (como antes). Así una cita a las
  09:00 sigue siendo a las 09:00 aunque cambie el horario de verano o se lea desde otra zona.
- Tablas nuevas (`audit_logs`): `timestamptz` en UTC, como pide el ADR. Pasar las antiguas a UTC es una fase posterior (junto con los
  ids UUID, ADR 0003 §8).

## Frontend

- Las fechas de negocio llegan sin zona (`2026-12-19T09:00:00`) y se muestran tal cual.
- Las que llegan con zona (registro de actividad) se formatean con `Intl.DateTimeFormat(..., { timeZone: selectedBranch.timeZone })`.

## Pruebas

`backend/src/VetSaas.Tests/BranchClockTests.cs`: 04:59 UTC del 20 es todavía el 19 en Lima (y ya el 20 en Madrid); 05:00 UTC cambia el
día; cambio de mes y año por sucursal; zona inválida o sin sucursal → `America/Lima`; conversión a UTC del inicio del día.
