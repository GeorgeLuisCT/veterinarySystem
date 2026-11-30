import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";

export type LoginResponse = {
  token?: string;
  branches?: BranchResponse[];
};
