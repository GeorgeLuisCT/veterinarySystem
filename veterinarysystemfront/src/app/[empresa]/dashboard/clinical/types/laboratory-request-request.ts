import { z } from "zod";
import { LabRequestStatus } from "../enums/lab-request-status";

const nullableStr = z.string().transform((v) => v.trim()).optional().nullable();

export const laboratoryRequestItemSchema = z.object({
  testId: z.string(),
  unitPrice: z.number(),
  quantity: z.number(),
  notes: nullableStr,
});

export const createLaboratoryRequestSchema = z.object({
  animalId: z.string(),
  laboratoryId: z.string(),
  requestingEmployeeId: z.string().optional().nullable(),
  clinicalNotes: nullableStr,
  items: z.array(laboratoryRequestItemSchema).min(1),
});

export type CreateLaboratoryRequest = z.infer<typeof createLaboratoryRequestSchema>;

export const resultValueItemSchema = z.object({
    parameterId: z.string(),
    numericValue: z.number().optional().nullable(),
    textValue: z.string().optional().nullable(),
    booleanValue: z.boolean().optional().nullable(),
    comment: nullableStr,
    unitOverride: nullableStr,
});

export const addResultValuesSchema = z.object({
    results: z.array(resultValueItemSchema).min(1),
});

export type AddResultValuesRequest = z.infer<typeof addResultValuesSchema>;


export const updateLabRequestStatusSchema = z.object({
  status: z.nativeEnum(LabRequestStatus),
});

export type UpdateLabRequestStatusRequest = z.infer<typeof updateLabRequestStatusSchema>;

