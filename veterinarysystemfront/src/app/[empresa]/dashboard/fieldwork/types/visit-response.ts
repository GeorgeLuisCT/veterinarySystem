import { FieldVisitStatus } from '../enums/field-visit-status';
import { ProductUnitType } from '@/app/[empresa]/dashboard/inventory/_enums/product-unit-type';
import { AdministrationRoute } from '@/app/[empresa]/dashboard/inventory/_enums/administration-route';
import { AnimalSpecies } from '@/app/[empresa]/dashboard/crm/patients/enums/animal-species';
import { ProductSummaryResponse } from '../../inventory/_types/product-response';

export interface FieldVisitCompanionResponse {
  employeeId: string;
  employeeName: string;
}

export interface FieldVisitSummaryResponse {
  id: string;
  farmId?: string | null;
  farmName?: string | null;
  zoneId?: string | null;
  zoneName?: string | null;
  scheduledDateTime: string;
  status: FieldVisitStatus;
  fieldVetId?: string | null;
  fieldVetName?: string | null;
  vehicleId?: string | null;
  vehicleName?: string | null;
  objective?: string | null;
  companions: FieldVisitCompanionResponse[];
}

export interface FieldVisitResponse extends FieldVisitSummaryResponse {
  serviceItems: FieldVisitServiceItemResponse[];
  productUsages: FieldVisitProductUsageResponse[];
  biosecurity?: FieldVisitBiosecurityResponse | null;
  attachments: FieldVisitAttachmentResponse[];
  report: FieldVisitReportResponse | null;
}

export interface FieldVisitServiceItemResponse {
  id: string;
  clinicalServiceId: string;
  clinicalServiceName: string;
  quantity: number;
  unitPrice: number;
  performedById?: string | null;
  performedByName?: string | null;
  notes?: string | null;
  animals: FieldVisitServiceAnimalResponse[];
  groups: FieldVisitServiceGroupResponse[];
  products: FieldVisitServiceProductResponse[];
}

export interface FieldVisitServiceAnimalResponse {
  id: string;
  animalId: string | null;
  animalName: string | null;
  species: AnimalSpecies | null;
  breed: string | null;
}

export interface FieldVisitServiceGroupResponse {
  id: string;
  species: AnimalSpecies | null;
  breed: string | null;
  quantity: number | null;
  description: string | null;
}

export interface FieldVisitServiceProductResponse {
  id: string;
  product: ProductSummaryResponse | null;
  dose: number | null;
  unit: ProductUnitType;
  administrationRoute: AdministrationRoute;
}

export interface FieldVisitProductUsageResponse {
  id: string;
  productId: string;
  productName: string;
  unit: ProductUnitType;
  quantityUsed: number;
  unitPrice?: number | null;
  subtotal?: number | null;
  vehicleId?: string | null;
  vehicleName?: string | null;
  notes?: string | null;
}

export interface FieldVisitAttachmentResponse {
  id: string;
  fileName: string;
  fileUrl: string;
  mimeType?: string | null;
}

export interface FieldVisitBiosecurityResponse {
  vehicleAndEquipmentCleaned: boolean;
  ppeUsed: boolean;
  handHygiene: boolean;
  notes?: string | null;
}

export interface FieldVisitReportResponse {
  id: string;
  version: number;
  findings?: string | null;
  diagnoses?: string | null;
  recommendations?: string | null;
  updatedAt?: string | null;
}

export interface FieldVisitListParams {
  page?: number;
  size?: number;
  q?: string;
  status?: FieldVisitStatus;
  vetId?: string;
  farmId?: string;
  zoneId?: string;
  vehicleId?: string;
  from?: string;
  to?: string;
}
