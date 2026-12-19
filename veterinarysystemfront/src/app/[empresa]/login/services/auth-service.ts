import axios from "axios";
import { LoginResponse } from "../types/auth";
import { getAaxiosErrorMessage } from "@/helpers/error";
import { authUrl, logout } from "@/services/session";

/**
 * Login contra el BFF de la clínica (`/<clínica>/api/auth/login`): la clínica sale de la ruta, el BFF guarda los tokens en
 * cookies HttpOnly y aquí solo vuelven las sucursales para elegir.
 */
export const login = async (email: string, password: string): Promise<LoginResponse> => {
  try {
    const { data } = await axios.post<LoginResponse>(authUrl("login"), { email, password });
    return data;
  } catch (error: unknown) {
    throw new Error(getAaxiosErrorMessage(error));
  }
};

export const useLogout = () => () => {
  void logout();
};
