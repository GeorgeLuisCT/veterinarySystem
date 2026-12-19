import axios from "axios";
import { getAaxiosErrorMessage } from "@/helpers/error";
import { authUrl } from "@/services/session";

/** Fija la sucursal de la sesión: el BFF renueva los tokens (cookies HttpOnly) con la sucursal elegida. */
export const selectBranch = async (branchId?: number): Promise<void> => {
  try {
    await axios.post(authUrl("select-branch"), { branchId });
  } catch (err) {
    throw new Error(getAaxiosErrorMessage(err) || "No se pudo seleccionar la sucursal");
  }
};
