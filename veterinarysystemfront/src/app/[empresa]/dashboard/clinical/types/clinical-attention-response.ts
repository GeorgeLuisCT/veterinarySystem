import { BranchResponse } from "../../branche/types/branch-response";
import { AdministrationRoute } from "../../inventory/_enums/administration-route";
import { ProductUnitType } from "../../inventory/_enums/product-unit-type";
import { ProductSummaryResponse } from "../../inventory/_types/product-response";
import { AnimalBasicResponse } from "../../crm/patients/types/animal-basic-response";
import { SurgicalOrderStatus } from "../../schedule/enums/surgical-order-status";
import { AttentionSummaryResponse } from "../../schedule/types/attention-response";
import { ClinicalAttentionStatus } from "../enums/clinical-attention-status";
import { ClinicalServiceCategory } from "../enums/clinical-service-category";
import { FrequencyUnit } from "../enums/frequency-unit";
import { LabRequestStatus } from "../enums/lab-request-status";


export interface ClinicalAttentionSummaryResponse {
  id: string;
  version: number;
  attentionId: string;
  status: ClinicalAttentionStatus;
  visitDate: string;
  animalBasicResponse: AnimalBasicResponse;
  clinicalServiceName: string;
  branch: BranchResponse;
  attendingEmployeeId: string | null;
  attendingEmployeeFullName: string | null;
}

export interface MedicationAdministrationResponse {
  id: string;
  productId: string;
  productName: string;
  administeredAt: string;
  doseAmount: number | null;
  doseUnit: ProductUnitType | null;
  route: AdministrationRoute | null;
  frequencyValue: number | null;
  frequencyUnit: FrequencyUnit | null;
  administeredByEmployeeId: string | null;
  administeredByEmployeeFullName: string | null;
  notes: string | null;
}

export interface ClinicalServiceProductResponse {
  id: string;
  product: ProductSummaryResponse;
  dose: number;
  unit: ProductUnitType;
  administrationRoute: AdministrationRoute;
}


export interface ClinicalServiceItemResponse {
  id: string;
  clinicalServiceId: string;
  clinicalServiceName: string;
  clinicalServiceCategory: ClinicalServiceCategory;
  products: ClinicalServiceProductResponse[];
  unitPrice: number;
  quantity: number;
  subtotal: number;
  notes: string | null;
}

export interface LaboratoryRequestItemResponse {
  id: string;
  testName: string;
  sampleType: string | null;
  unitPrice: number;
  quantity: number;
  subtotal: number;
  notes: string | null;
}

export interface LaboratoryRequestResponse {
  id: string;
  laboratoryId: string;
  laboratoryName: string;
  requestingEmployeeId: string | null;
  requestingEmployeeFullName: string | null;
  status: LabRequestStatus;
  createdAt: string;
  clinicalNotes: string | null;
  items: LaboratoryRequestItemResponse[];
}

export interface SurgicalOrderResponse {
  id: string;
  animalId: string;
  animalName: string;
  operationRoomName: string | null;
  operationRoomId: string | null;
  recommendedServiceId: string | null;
  recommendedServiceName: string | null;
  requestedById: string;
  requestedByFullName: string;
  status: SurgicalOrderStatus;
  notes: string | null;
  createdAt: string;
  updatedAt: string;
  scheduledAppointmentId: string | null;
  scheduledAppointmentStart: string | null;
}


export interface ClinicalAttentionDetailResponse {
  id: string;
  version: number;
  attentionId: string | null;
  status: ClinicalAttentionStatus;
  visitDate: string;
  subjective: string | null;
  objective: string | null;
  assessment: string | null;
  plan: string | null;
  weightKg: number | null;
  temperatureCelsius: number | null;
  heartRate: number | null;
  respiratoryRate: number | null;
  summary: ClinicalAttentionSummaryResponse;
  attention: AttentionSummaryResponse;
  medicationAdministrations: MedicationAdministrationResponse[];
  serviceItems: ClinicalServiceItemResponse[];
  surgicalOrders: SurgicalOrderResponse[];
  laboratoryRequests: LaboratoryRequestResponse[];
}

export interface ClinicalAttentionPatchResponse {
  id: string;
  version: number;
  status: ClinicalAttentionStatus;
  updated: Record<string, unknown>;
  summary: ClinicalAttentionSummaryResponse;
}

export interface ClinicalAttentionStatusGroupResponse {
  status: ClinicalAttentionStatus;
  attentions: ClinicalAttentionSummaryResponse[];
}


export interface ClinicalAttentionCreatedResponse {
  animalId: string;
  attentionId: string;
  clinicalAttentionId: string;
  status: ClinicalAttentionStatus;
}
