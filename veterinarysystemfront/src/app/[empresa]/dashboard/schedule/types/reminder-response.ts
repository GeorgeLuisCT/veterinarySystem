import { AnimalSpecies } from "@/app/[empresa]/dashboard/crm/patients/enums/animal-species";
import { ReminderStatus } from "../enums/reminder-status";
import { ReminderType } from "../enums/reminder-type";

export interface ReminderListItemResponse {
  id: string | null;
  externalId: string | null;
  automatic: boolean;
  deletable: boolean;
  reminderType: ReminderType;
  status: ReminderStatus;
  dueDate: string;
  subject: string;
  detail?: string | null;
  animalId: string;
  animalName: string;
  animalSpecies: AnimalSpecies;
  ownerId?: string | null;
  ownerName?: string | null;
  ownerPhone?: string | null;
  ownerEmail?: string | null;
  branchName?: string | null;
}

export interface ReminderCreateRequest {
  animalId: string;
  reminderType: ReminderType;
  dueDate: string;
}

export interface ReminderListParams {
  page?: number;
  size?: number;
  query?: string;
  types?: ReminderType[];
  statuses?: ReminderStatus[];
  dueFrom?: string;
  dueTo?: string;
  includeManual?: boolean;
  includeAutomatic?: boolean;
}
