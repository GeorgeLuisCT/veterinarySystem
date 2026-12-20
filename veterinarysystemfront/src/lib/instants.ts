/**
 * Instantes (ADR 0003 §5): el backend guarda y devuelve los instantes en UTC (`...Z`). La pantalla trabaja con la hora
 * de pared de la sucursal de la sesión, así que el cliente de API convierte cada instante con zona a texto sin zona
 * (`YYYY-MM-DDTHH:mm:ss`) en la zona de la sucursal. Al enviar, un valor sin zona el backend lo interpreta en esa misma
 * sucursal; las fechas de calendario (`YYYY-MM-DD`) no se tocan.
 */
export const DEFAULT_TIME_ZONE = "America/Lima";

let displayZone = DEFAULT_TIME_ZONE;

/** Zona en la que se muestran los instantes (la de la sucursal elegida). */
export function setDisplayTimeZone(zone: string | null | undefined): void {
  displayZone = zone || DEFAULT_TIME_ZONE;
}

export function getDisplayTimeZone(): string {
  return displayZone;
}

const INSTANT = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:?\d{2})$/;

const formatters = new Map<string, Intl.DateTimeFormat>();
function formatterFor(zone: string): Intl.DateTimeFormat {
  let f = formatters.get(zone);
  if (!f) {
    f = new Intl.DateTimeFormat("en-CA", {
      timeZone: zone,
      year: "numeric",
      month: "2-digit",
      day: "2-digit",
      hour: "2-digit",
      minute: "2-digit",
      second: "2-digit",
      hourCycle: "h23",
    });
    formatters.set(zone, f);
  }
  return f;
}

/** ¿Es un instante con zona (`Z` u offset)? */
export const isInstant = (value: string): boolean => INSTANT.test(value);

/** Instante con zona → hora de pared en `zone`, sin zona (`YYYY-MM-DDTHH:mm:ss`). Otro texto se devuelve igual. */
export function toWallTime(value: string, zone: string = displayZone): string {
  if (!isInstant(value)) return value;
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  const parts = Object.fromEntries(formatterFor(zone).formatToParts(date).map((p) => [p.type, p.value]));
  return `${parts.year}-${parts.month}-${parts.day}T${parts.hour}:${parts.minute}:${parts.second}`;
}

/** Recorre una respuesta y pasa sus instantes a hora de pared de la sucursal. */
export function wallTimesIn<T>(data: T, zone: string = displayZone): T {
  if (typeof data === "string") return toWallTime(data, zone) as unknown as T;
  if (Array.isArray(data)) return data.map((item) => wallTimesIn(item, zone)) as unknown as T;
  if (data && typeof data === "object" && Object.getPrototypeOf(data) === Object.prototype) {
    const out: Record<string, unknown> = {};
    for (const [key, value] of Object.entries(data as Record<string, unknown>)) out[key] = wallTimesIn(value, zone);
    return out as T;
  }
  return data;
}
