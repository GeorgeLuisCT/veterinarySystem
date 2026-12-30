export interface CustomerSummaryResponse {
    id: string;
    name: string;
    documentNumber: string;
    documentTypeName: string;
    phoneNumber?: string;
    email?: string;
    isActive: boolean;
  }
  