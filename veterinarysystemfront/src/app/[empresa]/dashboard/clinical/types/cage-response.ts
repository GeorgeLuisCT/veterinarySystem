import { HospitalizationStatus } from "@/app/[empresa]/dashboard/clinical/enums/hospitalization-status";
import { AdmissionTiming } from "../enums/admission-timing";
import { HospitalizationCause } from "../enums/hospitalization-cause";
import { CageSize } from "../enums/cage-size";
import { AnimalBasicResponse } from "../../crm/patients/types/animal-basic-response";
import { HospitalizationVitalSignResponse, EvolutionNoteResponse } from "./hospitalization-response";

export interface CageResponse {
  id: string;
  name: string;
  size: CageSize;
  occupied: boolean;
  branchId: string;
  branchName: string;
  currentHospitalization?: CurrentHospitalizationBrief | null;
}

export interface CurrentHospitalizationBrief {
  id: string;
  animalBasicResponse: AnimalBasicResponse;
  status: HospitalizationStatus;
  admissionDate: string;
  admissionTiming: AdmissionTiming;
  cause?: HospitalizationCause | null;
  clinicalServiceId?: string | null;
  clinicalServiceName?: string | null;
  attentionId?: string | null;
  latestVitalSign?: HospitalizationVitalSignResponse | null;
  nextTreatmentSchedule?: TreatmentScheduleBriefResponse | null;
  latestEvolutionNote?: EvolutionNoteResponse | null;
}

export interface TreatmentScheduleBriefResponse {
  id: string;
  treatmentName: string;
  scheduledTime?: string;
  completed: boolean;
}
