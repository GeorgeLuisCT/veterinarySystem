import { BranchResponse } from "../../branche/types/branch-response";
import { AppointmentStatus } from "../enums/appointment-status";
import { AppointmentType } from "../enums/appointment-type";

export interface AppointmentListParams {
  type?: AppointmentType;
  status?: AppointmentStatus;
  startDate?: string;
  endDate?: string;
  assignedEmployeeId?: string;
}

export interface AppointmentSummaryResponse {
  id: string;
  type: AppointmentType;
  status: AppointmentStatus;
  startDateTime: string;
  estimatedDurationMinutes: number | null;
  branch: BranchResponse;
  animalId: string;
  animalName: string;
  assignedEmployeeId: string | null;
  assignedEmployeeFullName: string | null;
}

export interface ClinicalAppointmentDetailResponse {
  clinicalServiceId: string;
  clinicalServiceName: string;
  veterinarianId: string;
  veterinarianFullName: string;
  consultationReason: string | null;
  clinicalNotes: string | null;
}

export interface SurgicalAppointmentDetailResponse {
  orderId: string;
  finalServiceId: string;
  finalServiceName: string;
  surgeonId: string;
  surgeonFullName: string;
  anesthetistId: string | null;
  anesthetistFullName: string | null;
  operatingRoomId: string | null;
  operatingRoomName: string | null;
  prepInstructions: string | null;
}

export interface GroomingAppointmentDetailResponse {
  clinicalServiceId: string;
  clinicalServiceName: string;
  stylistId: string;
  stylistFullName: string;
  ownerSpecialNotes: string | null;
}

export interface AppointmentDetailResponse extends AppointmentSummaryResponse {
  clinicalDetail: ClinicalAppointmentDetailResponse | null;
  groomingDetail: GroomingAppointmentDetailResponse | null;
  surgicalDetail: SurgicalAppointmentDetailResponse | null;
}
