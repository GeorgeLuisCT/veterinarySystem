
export interface UserSummaryResponse {
  userId: string;
  /** Correo con el que inicia sesión (puede diferir del correo de contacto del empleado). */
  loginEmail: string;
  cantRoles: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  burden: string;
  branchNames: string;
  active: boolean;
}
