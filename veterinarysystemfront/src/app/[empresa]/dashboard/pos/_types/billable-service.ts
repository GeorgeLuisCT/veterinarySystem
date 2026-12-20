import { BillableServiceType } from "./sale-enums";

export interface BillableServiceItem {
  type: BillableServiceType;
  itemId: string;
  description: string;
  branchId?: string;
  unitPrice: number;
  quantity: number;
  taxRate?: number;
  metadataJson?: string;
}

export interface BillableServiceListParams {
  branchId?: string;
  attentionId?: string;
  patientId?: string;
  search?: string;
  pendingOnly?: boolean;
}

