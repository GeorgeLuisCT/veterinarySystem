export interface FieldRouteStopResponse {
  id: string;
  position: number;
  fieldVisitId: string;
  farmName?: string | null;
  eta?: string | null;
}

export interface FieldRouteDayResponse {
  id: string;
  routeDate: string;
  employeeId?: string | null;
  employeeName?: string | null;
  vehicleId?: string | null;
  vehicleName?: string | null;
  stops: FieldRouteStopResponse[];
}

