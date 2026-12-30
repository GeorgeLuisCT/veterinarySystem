import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";

/** Respuesta del BFF al iniciar sesión: los tokens quedan en cookies HttpOnly; solo llegan las sucursales para elegir. */
export type LoginResponse = {
  branches?: BranchResponse[];
};
