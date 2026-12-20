import api from "@/services/api";
import { BranchResponse } from "../types/branch-response";

export const BranchService = {
  getBranches: async (query?: string): Promise<BranchResponse[]> => {
    const params: Record<string, string> = {};

    if (query?.trim()) {
      params["search"] = query.trim();
    }

    const response = await api.get<BranchResponse[]>("/branches", {
      params,
    });

    return response.data;
  },

  /** Cambia nombre, dirección o zona horaria (IANA) de una sede; requiere el permiso branches.manage. */
  updateBranch: async (
    id: string,
    body: { name?: string; location?: string; timeZone?: string }
  ): Promise<BranchResponse> => {
    const response = await api.put<BranchResponse>(`/branches/${id}`, body);
    return response.data;
  },

  getBranchesByLoggedEmployee: async (): Promise<BranchResponse[]> => {
    const response = await api.get<BranchResponse[]>("/branches/by-employee");
    return response.data;
  },

};
