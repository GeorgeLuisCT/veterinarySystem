import { BranchResponse } from "../../branche/types/branch-response";
import { ProductUnitType } from "../../inventory/_enums/product-unit-type";
import { AdministrationRoute } from "../../inventory/_enums/administration-route";
import { FrequencyUnit } from "../enums/frequency-unit";
import { SurgicalReportStatus } from "../enums/surgical-report-status";
import { AnestheticPhase } from "../enums/anesthetic-phase";
import { AnimalBasicResponse } from "../../crm/patients/types/animal-basic-response";

export interface SurgicalReportSummaryResponse {
  id: string;
  version: number;
  attentionId: string;
  surgeryStartAt: string;
  surgeryEndAt: string;
  status: SurgicalReportStatus;
  animalBasicResponse: AnimalBasicResponse;
  branch: BranchResponse;
  surgeonId: string | null;
  surgeonFullName: string | null;
  clinicalServiceName: string | null;
  anesthesiologistId: string | null;
  anesthesiologistFullName: string | null;
  assistantId: string | null;
  assistantFullName: string | null;
  operatingRoomId: string | null;
  operatingRoomName: string | null;
}

export interface AnestheticDrugResponse {
  id: string;
  productId: string | null;
  productName: string | null;
  phase: AnestheticPhase;
  doseAmount: number | null;
  doseUnit: ProductUnitType | null;
  route: AdministrationRoute | null;
}

export interface SurgicalMaterialResponse {
  id: string;
  productId: string | null;
  productName: string | null;
  unregisteredProductName: string | null;
  quantity: number;
  unitType: ProductUnitType;
}

export interface PostOperativeIndicationResponse {
  id: string;
  productId: string | null;
  productName: string | null;
  nonDrugInstruction: string | null;
  doseAmount: number | null;
  doseUnit: ProductUnitType | null;
  frequencyValue: number | null;
  frequencyUnit: FrequencyUnit | null;
  route: AdministrationRoute | null;
}

export interface SurgicalReportDetailResponse {
  id: string;
  version: number;
  attentionId: string;
  surgicalOrderId: string | null;
  status: SurgicalReportStatus;
  surgeryStartAt: string;
  surgeryEndAt: string;
  surgeonId: string | null;
  surgeonFullName: string | null;
  anesthesiologistId: string | null;
  anesthesiologistFullName: string | null;
  assistantId: string | null;
  assistantFullName: string | null;
  operatingRoomId: string | null;
  operatingRoomName: string | null;
  monitoring: string | null;
  findings: string | null;
  surgicalTechniqueDescription: string | null;
  summary: SurgicalReportSummaryResponse;
  anestheticProtocol: AnestheticDrugResponse[];
  materialsUsed: SurgicalMaterialResponse[];
  postOperativeIndications: PostOperativeIndicationResponse[];
}

export interface SurgicalReportCreatedResponse {
  surgicalReportId: string;
  attentionId: string;
  surgeryStartAt: string;
  surgeryEndAt: string;
  surgeonId: string;
}

export interface SurgicalReportPatchResponse {
  id: string;
  version: number;
  status: SurgicalReportStatus;
  updated: Record<string, unknown>;
  summary: SurgicalReportSummaryResponse;
}
