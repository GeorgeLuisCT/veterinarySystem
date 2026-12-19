import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";

export type UserInfo = {
    userId: number;
    /** Correo con el que inicia sesión (puede diferir del correo de contacto del empleado). */
  loginEmail: string;
    /** Códigos de rol (los de fábrica empiezan por ROLE_; los propios de la clínica por ROLE_X_). */
    roles: string[];
    /** Permisos efectivos (unión de los de sus roles): con esto se muestra u oculta cada pantalla y acción. */
    permissions: string[];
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
    /** Correo del soporte de la plataforma cuando la sesión es una suplantación; null en una sesión normal. */
    impersonatedBy?: string | null;
};
