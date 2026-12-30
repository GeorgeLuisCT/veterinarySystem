import api from "@/services/api";

/** Rol de la clínica (`/api/roles`). `locked` = administrador: tiene todo y no se edita. */
export interface RoleResponse {
  id: string;
  code: string;
  name: string;
  description: string | null;
  isSystem: boolean;
  locked: boolean;
  permissions: string[];
  users: number;
}

export interface PermissionInfo {
  code: string;
  group: string;
  label: string;
}

export interface PermissionGroup {
  group: string;
  permissions: PermissionInfo[];
}

export interface RoleRequest {
  name: string;
  description?: string | null;
  permissions: string[];
}

export const RolesService = {
  list: async (): Promise<RoleResponse[]> => (await api.get<RoleResponse[]>("/roles")).data,
  permissions: async (): Promise<PermissionGroup[]> => (await api.get<PermissionGroup[]>("/roles/permissions")).data,
  create: async (body: RoleRequest): Promise<RoleResponse> => (await api.post<RoleResponse>("/roles", body)).data,
  update: async (id: string, body: RoleRequest): Promise<RoleResponse> => (await api.put<RoleResponse>(`/roles/${id}`, body)).data,
  remove: async (id: string): Promise<void> => {
    await api.delete(`/roles/${id}`);
  },
  /** Reemplaza los roles de un usuario (códigos). Vale desde su siguiente token (≤ 15 min o al volver a entrar). */
  setUserRoles: async (userId: string, roles: string[]): Promise<void> => {
    await api.put(`/user/${userId}/roles`, { roles });
  },
};

export default RolesService;
