import api from "@/services/api";
import { getSessionToken, setSessionToken } from "@/services/session";

export const selectBranch = async (branchId?: number): Promise<string | null> => {
  try {
    const token = getSessionToken();
    if (!token) throw new Error("No token found");
    const { data } = await api.post(
      "/auth/select-branch",
      { branchId },
      { headers: { Authorization: `Bearer ${token}` } }
    );

    if (data.token) {
      setSessionToken(data.token);
      return data.token;
    }
  } catch (err) {
    console.error(err);
    throw new Error("Error selecting branch");
  }
  return null;
};
