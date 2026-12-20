"use client";

import { toWallSeconds, wallNow } from "@/lib/dates";

/**
 * Fecha y hora de un pago para enviarla al backend. Los valores sin zona son hora de pared de la sucursal (así los entrega
 * la API al cliente) y se envían tal cual, con segundos: el backend los interpreta en la sucursal de la sesión. Antes se les
 * agregaba `Z` y la hora se corría la diferencia horaria de la sucursal. Un valor con zona se lleva a la hora de pared.
 */
export const normalizeToIsoString = (value?: string | null): string | undefined => {
  if (!value) return undefined;
  const trimmed = value.trim();
  if (!trimmed) return undefined;

  const candidate = trimmed.replace(" ", "T");
  if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/.test(candidate)) return toWallSeconds(candidate);

  return wallNow();
};
