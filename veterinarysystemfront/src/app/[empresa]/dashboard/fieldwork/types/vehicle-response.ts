import { ProductUnitType } from '@/app/[empresa]/dashboard/inventory/_enums/product-unit-type';

export interface VehicleResponse {
  id: string;
  name: string;
  licensePlate?: string | null;
  assignedVetEmployeeId?: string | null;
  assignedVetName?: string | null;
  homeBranchId?: string | null;
  homeBranchName?: string | null;
  active: boolean;
}

export interface VehicleStockResponse {
  id: string;
  vehicleId: string;
  productId: string;
  productName: string;
  sku?: string | null;
  unit: ProductUnitType;
  quantity: number;
}

export interface ProductStockMovementResponse {
  id: string;
  movementType: string;
  productId: string;
  productName: string;
  unit?: ProductUnitType | null;
  quantityDelta: number;
  fromType: string;
  toType: string;
  vehicleId?: string | null;
  branchId?: string | null;
  fieldVisitId?: string | null;
  createdById?: string | null;
  createdAt: string;
  notes?: string | null;
}

export interface VehiclePingResponse {
  id: string;
  vehicleId: string;
  timestamp: string;
  latitude: number;
  longitude: number;
  speedKmh?: number | null;
  note?: string | null;
}
