import { describe, expect, it } from "vitest";
import { canOfferAllBranches, supportsAllBranches } from "./consolidated-views";

describe("«Todas las sucursales»", () => {
  it("se admite en listados cuyo backend acepta «sin sucursal»", () => {
    expect(supportsAllBranches("/dashboard/pos/sales/history")).toBe(true);
    expect(supportsAllBranches("/dashboard/pos/sales/history/0198-abc")).toBe(true);
    expect(supportsAllBranches("/dashboard/cashbox/history/")).toBe(true);
    expect(supportsAllBranches("/dashboard/reports")).toBe(true);
  });

  it("no se admite donde la sucursal es obligatoria", () => {
    expect(supportsAllBranches("/dashboard/pos/sales/new")).toBe(false);
    expect(supportsAllBranches("/dashboard/cashbox/current")).toBe(false);
    expect(supportsAllBranches("/dashboard/schedule/attentions")).toBe(false);
    expect(supportsAllBranches("/dashboard/grooming")).toBe(false);
    expect(supportsAllBranches("/dashboard")).toBe(false);
    expect(supportsAllBranches("/dashboard/pos/sales/history-otra")).toBe(false);
    expect(supportsAllBranches(null)).toBe(false);
  });

  it("solo se ofrece con permiso, más de una sucursal y pantalla compatible", () => {
    const base = { allowedByPermission: true, branchCount: 2, pathname: "/dashboard/reports" };
    expect(canOfferAllBranches(base)).toBe(true);
    expect(canOfferAllBranches({ ...base, branchCount: 1 })).toBe(false);
    expect(canOfferAllBranches({ ...base, allowedByPermission: false })).toBe(false);
    expect(canOfferAllBranches({ ...base, pathname: "/dashboard/pos/sales/new" })).toBe(false);
  });
});
