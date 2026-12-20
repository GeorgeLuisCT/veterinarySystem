/**
 * Fechas en la zona de la sucursal (ADR 0003 §5). Todo «hoy» o «ahora» del frontend sale de aquí: nunca de
 * `new Date().toISOString().slice(...)` (que da el día en UTC) ni de la hora del navegador.
 *
 * Convención de la app: la pantalla trabaja con la hora de pared de la sucursal, sin zona (`YYYY-MM-DDTHH:mm:ss`), que es lo
 * que `services/api.tsx` entrega y lo que el backend interpreta en la sucursal de la sesión. Los `Date` que usan los
 * selectores de fecha y los cálculos con date-fns son «de pared»: sus campos locales (año, mes, día, hora) son los de la zona
 * de la sucursal, aunque el navegador esté en otra zona.
 */
import { getDisplayTimeZone, toWallTime } from "@/lib/instants";

const pad2 = (n: number) => String(n).padStart(2, "0");

/** Hora de pared de la sucursal en el instante `at` (por defecto, ahora): `YYYY-MM-DDTHH:mm:ss`. */
export function wallNow(zone: string = getDisplayTimeZone(), at: Date | number = new Date()): string {
  return toWallTime(new Date(at).toISOString(), zone);
}

/** Día de hoy en la sucursal: `YYYY-MM-DD`. */
export function todayKey(zone: string = getDisplayTimeZone(), at: Date | number = new Date()): string {
  return wallNow(zone, at).slice(0, 10);
}

/** Hoy en la sucursal sin la hora (`YYYY-MM-DD`) o con ella hasta el minuto (`YYYY-MM-DDTHH:mm`) para `datetime-local`. */
export function wallNowMinutes(zone: string = getDisplayTimeZone(), at: Date | number = new Date()): string {
  return wallNow(zone, at).slice(0, 16);
}

/** `Date` de pared: sus campos locales son los de la sucursal ahora. Sirve de «ahora/hoy» para date-fns y los selectores. */
export function zonedNow(zone: string = getDisplayTimeZone(), at: Date | number = new Date()): Date {
  return parseWall(wallNow(zone, at));
}

/** `YYYY-MM-DD[THH:mm[:ss]]` → `Date` de pared (campos locales iguales al texto). */
export function parseWall(value: string): Date {
  const m = /^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2})(?::(\d{2}))?)?/.exec(value);
  if (!m) return new Date(NaN);
  return new Date(+m[1], +m[2] - 1, +m[3], +(m[4] ?? 0), +(m[5] ?? 0), +(m[6] ?? 0));
}

/** Día de calendario de un `Date` de pared (o elegido en un calendario): `YYYY-MM-DD`. No pasa por UTC. */
export function dayKey(d: Date): string {
  return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
}

/** Fecha y hora de un `Date` de pared: `YYYY-MM-DDTHH:mm:ss`. No pasa por UTC. */
export function wallDateTime(d: Date): string {
  return `${dayKey(d)}T${pad2(d.getHours())}:${pad2(d.getMinutes())}:${pad2(d.getSeconds())}`;
}

/** Igual que `wallDateTime` pero hasta el minuto (valor de `datetime-local`). */
export function wallDateTimeMinutes(d: Date): string {
  return wallDateTime(d).slice(0, 16);
}

/**
 * Normaliza un valor de fecha y hora a hora de pared con segundos. Un instante con zona (`Z`/offset) se lleva a la zona de la
 * sucursal; uno sin zona solo se completa o recorta. Otro texto se devuelve igual.
 */
export function toWallSeconds(value: string, zone: string = getDisplayTimeZone()): string {
  if (!value) return value;
  const wall = toWallTime(value, zone);
  if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(wall)) return `${wall}:00`;
  if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d+$/.test(wall)) return wall.slice(0, 19);
  return wall;
}

/** Rango «últimos `days` días hasta hoy» en la sucursal, para los filtros por defecto (se calcula al usarse, no al cargar el módulo). */
export function lastDaysRange(days: number, zone: string = getDisplayTimeZone(), at: Date | number = new Date()): { from: Date; to: Date } {
  const to = zonedNow(zone, at);
  const from = new Date(to.getFullYear(), to.getMonth(), to.getDate() - days, to.getHours(), to.getMinutes(), to.getSeconds());
  return { from, to };
}
