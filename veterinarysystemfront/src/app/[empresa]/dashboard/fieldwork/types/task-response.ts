import { FieldTaskPriority } from '../enums/field-task-priority';
import { FieldTaskStatus } from '../enums/field-task-status';
import { FieldVisitStatus } from '../enums/field-visit-status';

export interface FieldTaskSummaryResponse {
  id: string;
  title: string;
  farmId?: string | null;
  farmName?: string | null;
  zoneId?: string | null;
  zoneName?: string | null;
  priority: FieldTaskPriority;
  status: FieldTaskStatus;
  assignedToId?: string | null;
  assignedToName?: string | null;
  dueAt?: string | null;
  createdFieldVisitId?: string | null;
  createdFieldVisitStatus?: FieldVisitStatus | null;
  vehicleId?: string | null;
  vehicleName?: string | null;
}

export interface FieldTaskResponse extends FieldTaskSummaryResponse {
  description?: string | null;
}
