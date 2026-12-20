import { ProductUnitType } from "../_enums/product-unit-type";

export interface ProductSaleModeResponse {
  id: string;
  unitType: ProductUnitType;
  price: number;
  quantityEquivalent: number;
}
