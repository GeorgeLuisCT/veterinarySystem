import axios from "axios";
import { getTenant, withTenant } from "@/services/tenant";
import { wallTimesIn } from "@/lib/instants";

/**
 * Cliente de API único de la app. Habla solo con el BFF del mismo origen (`/<clínica>/api/proxy/...`), que agrega el
 * access token (cookie HttpOnly) y `X-Tenant`, y renueva la sesión si venció. Los errores llegan con el cuerpo único
 * `{code, message, errors, traceId}` (ver helpers/error.ts).
 */
const api = axios.create({
  headers: {
    "Content-Type": "application/json",
  },
});

api.interceptors.request.use((config) => {
  const tenant = getTenant();
  config.baseURL = tenant ? `/${tenant}/api/proxy` : "/api";
  return config;
});

// Los instantes llegan en UTC; la pantalla los usa en la hora de la sucursal (ver lib/instants.ts).
api.interceptors.response.use(
  (response) => {
    if (response.data && response.config.responseType !== "blob" && response.config.responseType !== "arraybuffer") {
      response.data = wallTimesIn(response.data);
    }
    return response;
  },
  (error) => {
    if (axios.isAxiosError(error) && typeof window !== "undefined") {
      const status = error.response?.status;
      const code = (error.response?.data as { code?: string } | undefined)?.code;
      const url = error.config?.url ?? "";
      // 401 tras fallar la renovación (o sesión de otra clínica): se vuelve al login de esta clínica.
      const sessionGone = (status === 401 && !url.startsWith("/auth/")) || code === "TENANT_MISMATCH";
      if (sessionGone && window.location.pathname.includes("/dashboard")) {
        window.location.href = withTenant("/login", getTenant());
      }
    }
    return Promise.reject(error);
  }
);

export default api;
