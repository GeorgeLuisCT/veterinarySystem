export interface ProductBatchSummaryResponse {
  id: string;
  batchNumber: string;
  expirationDate?: string | null;
}

export interface ProductBatchSearchResponse {
  id: string;
  batchNumber: string;
  productId: string;
  expirationDate: string | null;
}