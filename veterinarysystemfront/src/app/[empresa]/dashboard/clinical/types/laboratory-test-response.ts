import { LabUnit } from "../enums/lab-unit";
import { LabValueType } from "../enums/lab-value-type";

export interface LaboratoryStateResponse {
    laboratoryId: string;
    laboratoryName: string;
    active: boolean;
}

export interface LaboratoryTestSummaryResponse {
    id: string;
    code: string;
    name: string;
    price: number;
    active: boolean;
    laboratories: LaboratoryStateResponse[];
}

export interface LaboratoryTestResponse extends LaboratoryTestSummaryResponse {
    description?: string | null;
    parameters: LaboratoryTestParameterResponse[];
}

export interface LaboratoryTestParameterResponse {
    id: string;
    name: string;
    valueType: LabValueType;
    unit: LabUnit;
    allowedOptions?: string | null;
    refMin?: number | null;
    refMax?: number | null;
    refText?: string | null;
    decimals?: number | null;
}

export interface LaboratoryTestListParams {
    page?: number;
    size?: number;
    q?: string;
    laboratoryId?: string;
}

export interface LaboratoryTestQuickSearchResponse {
    id: string;
    code: string;
    name: string;
    price: number;
}
