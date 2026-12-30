export interface LaboratoryResponse {
  id: string;
  name: string;
  branchId?: string | null;
  branchName?: string | null;
  contactName?: string | null;
  contactPhone?: string | null;
  contactEmail?: string | null;
  notes?: string | null;
}
