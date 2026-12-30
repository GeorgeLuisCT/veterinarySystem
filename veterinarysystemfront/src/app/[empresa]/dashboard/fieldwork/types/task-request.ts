import { z } from 'zod';
import { FieldTaskStatus } from '../enums/field-task-status';

export const createTaskSchema = z.object({
  title: z.string().min(1, 'Ingresa un título'),
  zoneId: z.string().min(1).optional(),
  farmIds: z.array(z.string().min(1)).min(1, 'Selecciona al menos una finca'),
  description: z.string().max(2000).optional(),
  priority: z.string({ required_error: "La prioridad es obligatoria" }).min(1, "La prioridad es obligatoria"),
  status: z.nativeEnum(FieldTaskStatus).default(FieldTaskStatus.PENDING),
  dueAt: z.string().optional(),
});

export const updateTaskSchema = z.object({
  title: z.string().min(1, 'Ingresa un título'),
  zoneId: z.string().min(1).optional(),
  farmId: z.string().min(1),
  description: z.string().max(2000).optional(),
  priority: z.string({ required_error: "La prioridad es obligatoria" }).min(1, "La prioridad es obligatoria"),
  status: z.nativeEnum(FieldTaskStatus),
  dueAt: z.string().optional(),
});

export const assignTaskSchema = z.object({
  fieldVetId: z.string().min(1),
  vehicleId: z.string().min(1).optional(),
  companionIds: z.array(z.string().min(1)).optional().default([]),
  scheduledDateTime: z.string(),
  objective: z.string().max(1000).optional(),
});

export type CreateTaskRequest = z.infer<typeof createTaskSchema>;
export type UpdateTaskRequest = z.infer<typeof updateTaskSchema>;
export type AssignTaskRequest = z.infer<typeof assignTaskSchema>;
