import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";

export interface UserDetailResponse {
  userId: number;
  /** Correo con el que inicia sesión (puede diferir del correo de contacto del empleado). */
  loginEmail: string;
  active: boolean;
  /** Códigos de rol; el nombre se toma de /api/roles. */
  roles: string[];
  employeeId: number;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  burden: string;
  branches: BranchResponse[];
}
