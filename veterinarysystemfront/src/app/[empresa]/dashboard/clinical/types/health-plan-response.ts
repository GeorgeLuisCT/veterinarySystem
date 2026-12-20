export interface HealthPlanServiceItemResponse {
  id: string;
  clinicalServiceId: string;
  clinicalServiceName: string;
  quantity: number;
  notes?: string | null;
}

export interface HealthPlanResponse {
  id: string;
  name: string;
  description?: string | null;
  price: number;
  notes?: string | null;
  serviceItems: HealthPlanServiceItemResponse[];
}

export interface HealthPlanListParams {
  page?: number;
  size?: number;
  q?: string;
}
