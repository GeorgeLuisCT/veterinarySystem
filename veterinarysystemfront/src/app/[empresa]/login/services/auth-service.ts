import api from "@/services/api";
import { LoginResponse } from "../types/auth";
import { useRouter } from "@/lib/navigation";
import { clearSessionToken, setSessionToken } from "@/services/session";
import { getAaxiosErrorMessage } from "@/helpers/error";

// La empresa no se envía aquí: sale de la ruta (/<empresa>/login) y viaja en la cabecera X-Tenant (ver services/api.tsx).
export const login = async (username: string, password: string): Promise<LoginResponse> => {
  try {
    const { data }: { data: LoginResponse } = await api.post("/auth/login", { username, password });

    if (!data.token) throw new Error("No token received");

    setSessionToken(data.token);

    return data;
  } catch (error: unknown) {
    throw new Error(getAaxiosErrorMessage(error) || "Invalid credentials");
  }
};

export const useLogout = () => {
  const router = useRouter();

  return () => {
    clearSessionToken();
    router.push("/login");
  };
};
