import { HospitalizationStatus } from "../enums/hospitalization-status";
import { AdmissionTiming } from "../enums/admission-timing";
import { HospitalizationCause } from "../enums/hospitalization-cause";
import { ProductUnitType } from "@/app/[empresa]/dashboard/inventory/_enums/product-unit-type";

export interface HospitalizationSummaryResponse {
  id: string;
  animalId: string;
  animalName: string;
  cageId: string;
  cageName: string;
  branchId: string;
  branchName: string;
  admissionDate: string;
  status: HospitalizationStatus;
  admissionTiming: AdmissionTiming;
  cause?: HospitalizationCause | null;
  clinicalServiceId?: string | null;
  clinicalServiceName?: string | null;
  version: number;
}

export interface EvolutionNoteResponse {
  id: string;
  hospitalizationId: string;
  authorId: string;
  authorFullName: string;
  timestamp: string;
  note: string;
}

export interface TreatmentScheduleProductUsageResponse {
  id: string;
  productId: string;
  productName: string;
  quantity: number;
  unit: ProductUnitType;
}

export interface TreatmentScheduleResponse {
  id: string;
  hospitalizationId: string;
  treatmentName: string;
  scheduledTime: string;
  isCompleted: boolean;
  completedAt?: string;
  completedByEmployeeId?: string;
  completedByEmployeeFullName?: string;
  notes?: string;
  products?: TreatmentScheduleProductUsageResponse[];
}

export interface HospitalizationVitalSignResponse {
  id: string;
  hospitalizationId: string;
  weightKg?: number;
  temperatureCelsius?: number;
  heartRate?: number;
  respiratoryRate?: number;
  recordedAt: string;
  recordedByEmployeeId?: string;
  recordedByEmployeeFullName?: string;
}

export interface HospitalizationResponse {
  id: string;
  animalId: string;
  animalName: string;
  cageId: string;
  cageName: string;

  attentionId?: string | null;

  clinicalServiceId?: string | null;
  clinicalServiceName?: string | null;

  admissionTiming: AdmissionTiming;
  cause?: HospitalizationCause | null;

  admissionDate: string;
  dischargeDate?: string;

  admissionNotes: string;

  status: HospitalizationStatus;
  evolutionNotes: EvolutionNoteResponse[];
  treatmentSchedules: TreatmentScheduleResponse[];
  vitalSigns: HospitalizationVitalSignResponse[];
  version: number;
}

export interface HospitalizationPatchResponse {
  id: string;
  version: number;
  status: HospitalizationStatus;
  updated: Record<string, unknown>;
}
