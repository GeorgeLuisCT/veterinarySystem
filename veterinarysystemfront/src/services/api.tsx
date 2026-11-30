import axios from "axios";
import { getSessionToken } from "@/services/session";
import { getTenant } from "@/services/tenant";

const api = axios.create({
  baseURL: process.env.NEXT_PUBLIC_API_URL || "http://192.168.75.17:8080/api",
  headers: {
    "Content-Type": "application/json",
  },
  withCredentials: true, 
});

api.interceptors.request.use((config) => {
  const token = getSessionToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  // La empresa de la URL (/<empresa>/...). Sin sesión dice a qué clínica va la petición; con sesión, el backend
  // comprueba que coincida con la del token (403 si no).
  const tenant = getTenant();
  if (tenant) {
    config.headers["X-Tenant"] = tenant;
  }
  return config;
});

export default api;
