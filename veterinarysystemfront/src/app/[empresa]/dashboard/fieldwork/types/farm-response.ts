export interface FarmSummaryResponse {
  id: string;
  name: string;
  customerId?: string | null;
  customerName?: string | null;
  zoneId?: string | null;
  zoneName?: string | null;
}

export interface FarmResponse extends FarmSummaryResponse {
  locationDescription?: string | null;
  gpsCoordinates?: string | null;
  addressLabel?: string | null;
}

export interface FarmListParams {
  page?: number;
  size?: number;
  q?: string;
  customerId?: string;
  zoneId?: string;
}

