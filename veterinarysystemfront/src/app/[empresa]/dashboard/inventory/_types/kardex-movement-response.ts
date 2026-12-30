import { KardexMovementType } from "../_enums/kardex-movement-type";

export interface KardexMovementResponse {
  id: string;
  date: string;
  type: KardexMovementType;
  quantity: string;
  resultingStock: string;
  originId: string;
  originType: string;
  productName?: string | null;
  batchNumber?: string | null;
  expirationDate?: string | null;
}
