import { ProductPresentationType } from "../_enums/product-presentation-type";
import { ProductUnitType } from "../_enums/product-unit-type";
import { AdministrationRoute } from "../_enums/administration-route";
import { CategoryProductResponse } from "./category-product-response";


export interface ProductListParams {
  page?: number;
  size?: number;
  q?: string;
  categoryId?: string;
  branchId?: string;
  active?: boolean;
  presentation?: ProductPresentationType;
  unitType?: ProductUnitType;
  route?: AdministrationRoute;
  hasSaleModes?: boolean;
  availableOnly?: boolean;
  minStockAlertOnly?: boolean;
}

export interface SaleModeSummary {
  id: string;
  unitType: ProductUnitType;
  relativeQuantity: number;
  price: number;
  baseMode: boolean;
}

export interface ProductBasicResponse {
  id: string;
  name: string;
  sku: string;
  unitType: ProductUnitType;
  presentation: ProductPresentationType;
}

export interface BranchStockSummary {
  branchId: string;
  branchName: string;
  active: boolean;
  stockMainUnit: number;
  stockBaseUnitRemainder: number;
}

export interface ProductResponse {
  id: string;
  name: string;
  categoryResponse: CategoryProductResponse;
  description: string | null;
  minStock: number | null;
  sku: string;
  presentation: ProductPresentationType;
  unitType: ProductUnitType;
  contentTotal: number | null;
  standardPrice: number;
  administrationRoutes: AdministrationRoute[];
  saleModes: SaleModeSummary[];
  branchStocks: BranchStockSummary[];
  stockMainUnit: number;
  stockBaseUnitRemainder: number;
  isBelowMinStock: boolean;
  isAvailable: boolean;
}

export interface ProductSummaryResponse {
  id: string;
  name: string;
  categoryName: string | null;
  description: string | null;
  minStock: number | null;
  sku: string;
  presentation: ProductPresentationType;
  unitType: ProductUnitType;
  contentTotal: number | null;
  standardPrice: number;

  administrationRoutes: AdministrationRoute[];
  saleModes: SaleModeSummary[];
  branchStocks: BranchStockSummary[];

  stockMainUnit: number;
  stockBaseUnitRemainder: number;
  isBelowMinStock: boolean;
  isAvailable: boolean;
}

export interface ProductQuickSearchResponse {
  id: string;
  name: string;
  presentation: ProductPresentationType;
  sku: string;
  standardPrice: number;
  unitType: ProductUnitType;
  contentTotal: number;
}