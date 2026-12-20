import { FieldTeamStatus } from '../enums/field-team-status';

export interface TeamStatusResponse {
  employeeId: string;
  employeeName: string;
  status: FieldTeamStatus;
  currentVisitId?: string | null;
  currentVisitFarmId?: string | null;
  currentVisitFarmName?: string | null;
  currentVisitZoneId?: string | null;
  currentVisitZoneName?: string | null;
  locationText?: string | null;
  gpsCoordinates?: string | null;
}
