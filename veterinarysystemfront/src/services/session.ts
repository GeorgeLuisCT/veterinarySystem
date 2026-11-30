import Cookies from "js-cookie";
import { getTenant } from "@/services/tenant";

/**
 * Token de sesión en una cookie limitada a la ruta de la clínica (`Path=/coryvet`): el navegador solo la envía dentro de
 * esa clínica, así una sesión de coryvet nunca viaja a `/patitas`, y se puede tener una sesión por clínica a la vez.
 */
const TOKEN = "token";
const cookieExpiration = parseInt(process.env.NEXT_PUBLIC_COOKIE_EXPIRATION || "1", 10);

const cookiePath = () => {
  const tenant = getTenant();
  return tenant ? `/${tenant}` : "/";
};

export const getSessionToken = (): string | undefined => Cookies.get(TOKEN);

export function setSessionToken(token: string): void {
  Cookies.set(TOKEN, token, {
    expires: cookieExpiration,
    path: cookiePath(),
    secure: window.location.protocol === "https:",
    sameSite: "Strict",
  });
}

export function clearSessionToken(): void {
  Cookies.remove(TOKEN, { path: cookiePath() });
  Cookies.remove(TOKEN); // restos de antes de que la cookie fuera por clínica
}
