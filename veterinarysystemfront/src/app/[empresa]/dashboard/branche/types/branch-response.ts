export type BranchResponse = {
    id: number;
    name: string;
    location: string;
    /** Zona horaria IANA de la sede (p. ej. America/Lima): de ella sale «hoy» en agenda, caja y reportes. */
    timeZone?: string;
  };
  