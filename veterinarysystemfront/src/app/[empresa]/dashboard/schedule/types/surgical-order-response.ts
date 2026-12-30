import { SurgicalOrderStatus } from "../enums/surgical-order-status";

export interface SurgicalOrderListParams {
  page?: number;
  size?: number;
  status?: SurgicalOrderStatus;
  animalId?: string;
  branchId?: string;
  recommendedServiceId?: string;
}

export interface SurgicalOrderResponse {
  id: string;
  animalId: string;
  animalName: string;
  operationRoomName: string;
  operationRoomId: string;
  recommendedServiceId: string;
  recommendedServiceName: string;
  requestedById: string;
  requestedByFullName: string;
  status: SurgicalOrderStatus;
  notes: string | null;
  createdAt: string;
  updatedAt: string;
  scheduledAppointmentId: string | null;
  scheduledAppointmentStart: string | null;
}

export interface SurgicalOrderSummaryResponse {
  id: string;
  recommendedServiceId: string;
  recommendedServiceName: string;
  status: SurgicalOrderStatus;
  notes: string | null;
  createdAt: string;
}

