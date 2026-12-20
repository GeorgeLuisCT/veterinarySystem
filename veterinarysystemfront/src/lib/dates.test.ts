import { describe, expect, it } from "vitest";
import {
  dayKey,
  lastDaysRange,
  parseWall,
  todayKey,
  toWallSeconds,
  wallDateTime,
  wallNow,
  wallNowMinutes,
  zonedNow,
} from "./dates";

// 2026-12-20 04:30 UTC = 2026-12-19 23:30 en Lima (UTC-5): UTC ya está en el día siguiente.
const BORDE_LIMA = new Date("2026-12-20T04:30:00Z");

describe("hoy y ahora en la zona de la sucursal", () => {
  it("a las 23:30 en Lima, el día sigue siendo el 19 aunque en UTC sea el 20", () => {
    expect(BORDE_LIMA.toISOString().slice(0, 10)).toBe("2026-12-20");
    expect(todayKey("America/Lima", BORDE_LIMA)).toBe("2026-12-19");
    expect(wallNow("America/Lima", BORDE_LIMA)).toBe("2026-12-19T23:30:00");
    expect(wallNowMinutes("America/Lima", BORDE_LIMA)).toBe("2026-12-19T23:30");
  });

  it("un minuto después de la medianoche local cambia el día", () => {
    expect(todayKey("America/Lima", new Date("2026-12-20T05:00:00Z"))).toBe("2026-12-20");
    expect(todayKey("America/Lima", new Date("2026-12-20T04:59:59Z"))).toBe("2026-12-19");
  });

  it("una sucursal en otra zona (Madrid, UTC+1) ya está en el día siguiente", () => {
    expect(todayKey("Europe/Madrid", BORDE_LIMA)).toBe("2026-12-20");
    expect(wallNow("Europe/Madrid", BORDE_LIMA)).toBe("2026-12-20T05:30:00");
  });

  it("una zona al oeste de Lima (Los Ángeles, UTC-8) sigue en el día 19 a las 20:30", () => {
    expect(wallNow("America/Los_Angeles", BORDE_LIMA)).toBe("2026-12-19T20:30:00");
  });

  it("zonedNow da un Date de pared con los campos de la sucursal", () => {
    const d = zonedNow("America/Lima", BORDE_LIMA);
    expect([d.getFullYear(), d.getMonth() + 1, d.getDate(), d.getHours(), d.getMinutes()]).toEqual([2026, 12, 19, 23, 30]);
    expect(dayKey(d)).toBe("2026-12-19");
    expect(wallDateTime(d)).toBe("2026-12-19T23:30:00");
  });

  it("fin de año: 23:59 del 31 en Lima no salta al año siguiente", () => {
    expect(todayKey("America/Lima", new Date("2027-01-01T04:59:00Z"))).toBe("2026-12-31");
  });
});

describe("conversión de valores", () => {
  it("parseWall y dayKey son inversos y no pasan por UTC", () => {
    expect(dayKey(parseWall("2026-12-19T23:59:59"))).toBe("2026-12-19");
    expect(wallDateTime(parseWall("2026-12-19T23:59:59"))).toBe("2026-12-19T23:59:59");
    expect(parseWall("basura").getTime()).toBeNaN();
  });

  it("toWallSeconds lleva un instante a la hora de pared y completa los segundos", () => {
    expect(toWallSeconds("2026-12-20T04:30:00Z", "America/Lima")).toBe("2026-12-19T23:30:00");
    expect(toWallSeconds("2026-12-19T10:30", "America/Lima")).toBe("2026-12-19T10:30:00");
    expect(toWallSeconds("2026-12-19T10:30:00.000", "America/Lima")).toBe("2026-12-19T10:30:00");
    expect(toWallSeconds("", "America/Lima")).toBe("");
  });
});

describe("rangos por defecto", () => {
  it("«últimos 30 días» termina hoy en la sucursal, no en el día UTC", () => {
    const { from, to } = lastDaysRange(30, "America/Lima", BORDE_LIMA);
    expect(dayKey(to)).toBe("2026-12-19");
    expect(dayKey(from)).toBe("2026-11-19");
  });

  it("cruza el cambio de año", () => {
    const { from, to } = lastDaysRange(29, "America/Lima", new Date("2027-01-10T03:00:00Z"));
    expect(dayKey(to)).toBe("2027-01-09");
    expect(dayKey(from)).toBe("2026-12-11");
  });
});
