import axios from "axios";

/** Cuerpo único de error de la API (ADR 0003 §4). */
export interface ApiErrorBody {
  code: string;
  message: string;
  errors: { field: string; message: string }[] | null;
  traceId: string;
}

export function getApiError(error: unknown): ApiErrorBody | null {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as Partial<ApiErrorBody> | undefined;
    if (data && typeof data.code === "string" && typeof data.message === "string") {
      return { code: data.code, message: data.message, errors: data.errors ?? null, traceId: data.traceId ?? "" };
    }
  }
  return null;
}

/** Mensaje para mostrar al usuario a partir de cualquier error (de la API, de red o de JavaScript). */
export function getAaxiosErrorMessage(error: unknown): string {
  const api = getApiError(error);
  if (api) return api.message;
  if (axios.isAxiosError(error)) {
    if (!error.response) return "No se pudo conectar con el servidor. Revisa tu conexión";
    return "Error del servidor. Intenta nuevamente";
  }
  if (error instanceof Error) return error.message;
  return typeof error === "string" ? error : "Error desconocido";
}

/** Errores por campo (`{ email: "…" }`) para marcar los campos del formulario. */
export function getFieldErrors(error: unknown): Record<string, string> {
  const result: Record<string, string> = {};
  for (const e of getApiError(error)?.errors ?? []) if (!result[e.field]) result[e.field] = e.message;
  return result;
}
