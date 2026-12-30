export interface AnimalSummaryResponse {
    id: string;
    name: string;
    birthDate: string;
    breed?: string;
    speciesName: string;
    ownerName: string;
    isActive: boolean;
}
