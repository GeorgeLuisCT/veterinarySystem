import { z } from "zod";

/**
 * Identificadores (ADR 0003 §8): UUID v7 generados por el backend. En el frontend son SIEMPRE texto: nunca `Number(id)`,
 * `parseInt(id)` ni comparaciones con 0. «Sin valor» es `null`/`undefined` (o "" en un select vacío).
 */
export type Id = string;

/** UUID nulo: el backend lo usa para «Todas las sucursales». */
export const NIL_UUID = "00000000-0000-0000-0000-000000000000";

/** Hay un id de verdad (no vacío ni el UUID nulo). */
export const hasId = (id: string | null | undefined): id is string => !!id && id !== NIL_UUID;

/** Valor de un select/campo → id o undefined si está vacío. */
export const idOrUndefined = (value: unknown): string | undefined =>
  value === "" || value === null || value === undefined ? undefined : String(value);

/** Valor de un select/campo → id o null si está vacío. */
export const idOrNull = (value: unknown): string | null =>
  value === "" || value === null || value === undefined ? null : String(value);

/** Id obligatorio en un formulario (zod). */
export const requiredIdSchema = (required: string, invalid: string = required) =>
  z.string({ required_error: required, invalid_type_error: invalid }).min(1, invalid);

/** Id opcional en un formulario (zod): "" o null → undefined. */
export const optionalIdSchema = (invalid?: string) =>
  z.preprocess(
    (value) => idOrUndefined(value),
    z.string({ invalid_type_error: invalid }).min(1, invalid).optional()
  );

/** Id que puede quedar en null (zod): "" o undefined → undefined; null se respeta. */
export const nullableIdSchema = z.preprocess(
  (value) => (value === "" || value === undefined ? undefined : value === null ? null : String(value)),
  z.string().min(1).optional().nullable()
);

/** Orden por id: los UUID v7 crecen con el tiempo, así que comparar el texto equivale a ordenar por creación. */
export const compareIds = (a: string | null | undefined, b: string | null | undefined): number => {
  const x = a ?? "";
  const y = b ?? "";
  return x < y ? -1 : x > y ? 1 : 0;
};

/** Id de un segmento de ruta (`useParams`): texto tal cual o null si falta. */
export const routeId = (param: string | string[] | null | undefined): string | null => {
  const raw = Array.isArray(param) ? param[0] : param;
  return raw ? decodeURIComponent(raw) : null;
};
