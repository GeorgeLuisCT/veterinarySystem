import { PaymentMethod } from "../../pos/_types/sale-enums";
import { CashMovementType } from "./cash-session-enums";

export interface OpenCashSessionRequest {
  branchId: string;
  cashierId: string;
  openingAmount: number;
}

export interface CloseCashSessionRequest {
  countedClosingAmount: number;
  notes?: string;
  paymentTransfers: CashboxTransferAllocation[];
}

export interface CashboxTransferAllocation {
  paymentMethod: PaymentMethod;
  treasuryAccountId: string;
}

export interface RegisterCashMovementRequest {
  movementType: CashMovementType;
  amount: number;
  reason: string;
  registeredById: string;
  reference?: string;
}

export interface CashSessionHistoryParams {
  branchId?: string;
  cashierId?: string;
  startDate?: string;
  endDate?: string;
  page?: number;
  size?: number;
}