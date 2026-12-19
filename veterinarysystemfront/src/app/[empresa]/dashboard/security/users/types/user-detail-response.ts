import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";
import { RoleName } from "@/enums/role-name";

export interface UserDetailResponse {
  userId: number;
  /** Correo con el que inicia sesión (puede diferir del correo de contacto del empleado). */
  loginEmail: string;
  active: boolean;
  roles: RoleName[];
  employeeId: number;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  burden: string;
  branches: BranchResponse[];
}
