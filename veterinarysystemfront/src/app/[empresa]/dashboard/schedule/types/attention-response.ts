import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";
import { AttentionType } from "../enums/attention-type";
import { AttentionStatus } from "../enums/attention-status";
import { AnimalBasicResponse } from "../../crm/patients/types/animal-basic-response";

export interface AttentionListParams {
  page?: number;
  size?: number;
  type?: AttentionType;
  status?: AttentionStatus;
  branchId?: string;
  animalId?: string;
  emergency?: boolean;
  appointmentId?: string;
  clinicalServiceId?: string;
  startDate?: string;
  endDate?: string;
}

export interface AttentionSummaryResponse {
  id: string;
  checkInTime: string;
  status: AttentionStatus;
  type: AttentionType;
  emergency: boolean;

  animalId: string;
  animalName: string;

  branchId: string;
  branchName: string;

  attendingEmployeeId: string;
  attendingEmployeeFullName: string;

  clinicalServiceId: string | null;
  clinicalServiceName: string | null;

  appointmentId: string | null;
  surgicalOrderId: string | null;
}

export interface AttentionResponse {
  id: string;
  appointmentId: string | null;
  branch: BranchResponse;
  animalBasicResponse: AnimalBasicResponse;
  attendingEmployeeId: string | null;
  attendingEmployeeFullName: string | null;
  checkInTime: string;
  type: AttentionType;
  emergency: boolean;
  status: AttentionStatus;
  clinicalServiceId: string;
  clinicalServiceName: string;
}
