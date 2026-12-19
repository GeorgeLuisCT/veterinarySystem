import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";
import { RoleName } from "@/enums/role-name";

export type UserInfo = {
    userId: number;
    /** Correo con el que inicia sesión (puede diferir del correo de contacto del empleado). */
  loginEmail: string;
    roles: RoleName[]; 
    selectedBranch: BranchResponse;
    employeeId: number;
    firstName: string;
    lastName: string;
    email: string;
    phoneNumber: string;
    burden: string;
    companyId: number;
    companyName: string;
    industry: string;
    branches: BranchResponse[];
};
