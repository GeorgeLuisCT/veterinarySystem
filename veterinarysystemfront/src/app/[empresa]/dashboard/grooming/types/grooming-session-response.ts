import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";
import { ProductUnitType } from "@/app/[empresa]/dashboard/inventory/_enums/product-unit-type";
import { GroomingStatus } from "../enums/grooming-status";
import { AnimalBasicResponse } from "../../crm/patients/types/animal-basic-response";

export interface GroomingMaterialResponse {
  id: string;
  productId: string | null;
  productName: string | null;
  unregisteredProductName: string | null;
  quantity: number;
  unitType: ProductUnitType;
  unitPrice: number | null;
  subtotal: number | null;
}

export interface GroomingSessionSummaryResponse {
  id: string;
  version: number;
  attentionId: string;
  startedAt: string | null;
  finishedAt: string | null;
  status: GroomingStatus;
  animalBasicResponse: AnimalBasicResponse;
  serviceName: string | null;
  branch: BranchResponse | null;
  assignedProfessionalId: string | null;
  assignedProfessionalFullName: string | null;
  chargedPrice: number | null;
}

export interface GroomingSessionDetailResponse {
  id: string;
  version: number;
  attentionId: string;
  status: GroomingStatus;
  startedAt: string | null;
  finishedAt: string | null;
  assignedProfessionalId: string | null;
  assignedProfessionalFullName: string | null;
  chargedPrice: number | null;
  behaviorNotes: string | null;
  clinicalObservations: string | null;
  summary: GroomingSessionSummaryResponse;
  materialsUsed: GroomingMaterialResponse[];
  photoUrls: string[];
}

export interface GroomingSessionCreatedResponse {
  groomingSessionId: string;
  attentionId: string;
  startedAt: string | null;
  finishedAt: string | null;
  assignedProfessionalId: string | null;
  status: GroomingStatus;
}

export interface GroomingSessionPatchResponse {
  id: string;
  version: number;
  status: GroomingStatus;
  updated: Record<string, unknown>;
  summary: GroomingSessionSummaryResponse;
}
