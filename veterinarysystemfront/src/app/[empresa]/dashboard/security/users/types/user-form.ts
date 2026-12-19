import { z } from "zod";
import { RoleName } from "@/enums/role-name";

export const userCreateSchema = z
  .object({
    email: z.string().trim().min(1, "Ingresa el correo con el que iniciará sesión").email("Ingresa un correo válido"),
    password: z
      .string()
      .min(8, "La contraseña debe tener entre 8 y 128 caracteres")
      .max(128, "La contraseña debe tener entre 8 y 128 caracteres"),
    confirmPassword: z.string().min(1, "Confirma la contraseña"),
    employeeId: z
      .number({ coerce: true })
      .int()
      .positive("Selecciona un empleado"),
    roles: z.array(z.nativeEnum(RoleName)).min(1, "Selecciona al menos un rol"),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: "Las contraseñas no coinciden",
    path: ["confirmPassword"],
  });

export type UserCreateFormValues = z.infer<typeof userCreateSchema>;
