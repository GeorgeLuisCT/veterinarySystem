import { z } from 'zod';
import { FieldTeamStatus } from '../enums/field-team-status';

export const setTeamStatusSchema = z.object({
  employeeId: z.string().min(1),
  status: z.nativeEnum(FieldTeamStatus),
  currentVisitId: z.string().min(1).optional(),
  locationText: z.string().max(255).optional(),
  gpsCoordinates: z.string().max(255).optional(),
});
export type SetTeamStatusRequest = z.infer<typeof setTeamStatusSchema>;

