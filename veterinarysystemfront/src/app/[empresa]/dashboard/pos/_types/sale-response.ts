import { ProductUnitType } from "@/app/[empresa]/dashboard/inventory/_enums/product-unit-type";
import { BillableServiceType, PaymentMethod, SaleStatus, SalesDocumentType } from "./sale-enums";

export interface SaleDetailResponse {
  id: string;
  description: string;
  unitPrice: number;
  quantity: number;
  lineSubtotal: number;
  taxRate?: number;
  taxAmount?: number;
  productId?: string;
  productBatchId?: string;
  saleModeId?: string;
  unitType?: ProductUnitType;
  quantityEquivalent?: number;
  serviceType?: BillableServiceType;
  serviceItemId?: string;
  metadataJson?: string;
}

export interface SalePaymentResponse {
  id: string;
  amount: number;
  method: PaymentMethod;
  paidAt: string;
  reference?: string;
  notes?: string;
  cashSessionId?: string;
}

export interface SaleResponse {
  id: string;
  branchId: string;
  branchName: string;
  sellerId: string;
  sellerName: string;
  customerId?: string;
  customerName?: string;
  status: SaleStatus;
  documentType: SalesDocumentType;
  documentNumber: string;
  subtotal: number;
  taxTotal: number;
  grandTotal: number;
  createdAt: string;
  updatedAt: string;
  voidedAt?: string;
  voidReason?: string;
  sourceAttentionId?: string;
  notes?: string;
  details: SaleDetailResponse[];
  payments: SalePaymentResponse[];
}

export interface SaleSummaryResponse {
  id: string;
  documentType: SalesDocumentType;
  documentNumber: string;
  status: SaleStatus;
  grandTotal: number;
  createdAt: string;
  branchId: string;
  sellerId: string;
  customerId?: string;
  customerName?: string;
}
