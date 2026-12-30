"use client";

import React, { useEffect, useState, useCallback, useMemo } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from "@/components/ui/dialog";
import {
  Form,
  FormControl,
  FormField,
  FormItem,
  FormMessage,
} from "@/components/ui/form";
import { Textarea } from "@/components/ui/textarea";
import { FloatingLabelSelect } from "@/components/floating-label-select";

import { useToast } from "@/hooks/use-toast";
import { getAaxiosErrorMessage } from "@/helpers/error";

import { CageResponse } from "@/app/[empresa]/dashboard/clinical/types/cage-response";
import HospitalizationService from "../../service/hospitalization-service";
import CageService from "../../service/cage-service";
import AnimalService from "@/app/[empresa]/dashboard/crm/patients/service/animal-service";
import { AnimalPickerField } from "@/app/[empresa]/dashboard/crm/patients/components/animal-picker-field";
import {
  QuickAnimalView,
  QUICK_ANIMAL_DESCRIPTION,
  QUICK_ANIMAL_TITLE,
  quickAnimalLabel,
  useQuickAnimalView,
  type QuickCreatedAnimal,
} from "@/app/[empresa]/dashboard/crm/patients/components/quick-animal-view";

import { createHospitalizationSchema } from "../../types/hospitalization-request";
import { AdmissionTiming } from "../../enums/admission-timing";
import {
  HospitalizationCause,
  HospitalizationCauseOptions,
} from "../../enums/hospitalization-cause";
import { AnimalSpeciesLabels } from "@/app/[empresa]/dashboard/crm/patients/enums/animal-species";

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  cage: CageResponse;
  onSuccess: (updatedCage: CageResponse) => void;
}

type FormShape = z.infer<typeof createHospitalizationSchema>;
type Option = { id: string; label: string };

export function NewHospitalizationModal({ open, onOpenChange, cage, onSuccess }: Props) {
  const { toast } = useToast();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [animalOptions, setAnimalOptions] = useState<Option[]>([]);
  // Vista "Nueva mascota" dentro del modal (sin abrir otro modal ni perder lo llenado).
  const quickAnimal = useQuickAnimalView();
  const resetQuickAnimal = quickAnimal.reset;

  // Solo permitir: WAITING (ESPERA) y OTHER (OTROS)
  const causeOptionsLimited = useMemo(
    () =>
      HospitalizationCauseOptions.filter(
        (o) =>
          o.value === HospitalizationCause.WAITING ||
          o.value === HospitalizationCause.OTHER
      ),
    []
  );

  const form = useForm<FormShape>({
    resolver: zodResolver(createHospitalizationSchema),
    defaultValues: {
      cageId: cage.id,
      animalId: undefined,
      attentionId: null,
      admissionTiming: AdmissionTiming.NONE,
      cause: null, // el usuario podrá elegir WAITING u OTHER
      clinicalServiceId: null,
      admissionNotes: "",
    },
  });

  const fetchAnimals = useCallback(
    async (query?: string) => {
      try {
        const response = await AnimalService.searchAnimals(
          query?.trim() ? query.trim() : undefined,
          true
        );
        const opts: Option[] = response.map((a) => ({
          id: a.id,
          label: `${a.name} • ${a.ownerName ?? "Sin propietario"} • ${AnimalSpeciesLabels[a.species ?? ""]}`.trim(),
        }));
        setAnimalOptions(opts);
      } catch (error) {
        toast({
          variant: "destructive",
          title: "Error",
          description:
            getAaxiosErrorMessage(error) ?? "No se pudieron cargar las mascotas.",
        });
        setAnimalOptions([]);
      }
    },
    [toast]
  );

  const handleSearchAnimals = useCallback(
    (q: string) => {
      void fetchAnimals(q);
    },
    [fetchAnimals]
  );

  useEffect(() => {
    if (!open) return;
    void fetchAnimals();
  }, [open, fetchAnimals]);

  useEffect(() => {
    if (!open) resetQuickAnimal();
  }, [open, resetQuickAnimal]);

  const handleAnimalCreated = useCallback(
    (animal: QuickCreatedAnimal) => {
      const option = { id: animal.id, label: quickAnimalLabel(animal) };
      setAnimalOptions((prev) => [option, ...prev.filter((o) => o.id !== option.id)]);
      form.setValue("animalId", animal.id, { shouldValidate: true, shouldDirty: true });
    },
    [form]
  );

  const onSubmit = async (data: FormShape) => {
    setIsSubmitting(true);
    try {
      const created = await HospitalizationService.create(data);
      // El alta devuelve la hospitalización; el tablero se actualiza con la jaula ya ocupada.
      const updatedCage = await CageService.getById(created.cageId);
      toast({ title: "Éxito", description: "El paciente ha sido admitido a hospitalización." });
      onSuccess(updatedCage);
      onOpenChange(false);
    } catch (error) {
      toast({
        variant: "destructive",
        title: "Error",
        description:
          getAaxiosErrorMessage(error) ?? "No se pudo admitir al paciente.",
      });
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="overflow-hidden sm:max-w-[600px]" onEscapeKeyDown={quickAnimal.handleEscapeKeyDown}>
        <DialogHeader>
          <DialogTitle>{quickAnimal.active ? QUICK_ANIMAL_TITLE : `Admitir Paciente en ${cage.name}`}</DialogTitle>
          {quickAnimal.active && <DialogDescription>{QUICK_ANIMAL_DESCRIPTION}</DialogDescription>}
        </DialogHeader>

        <QuickAnimalView view={quickAnimal} idPrefix="hospitalization-new-animal" onCreated={handleAnimalCreated} />

        <div className={quickAnimal.mainClassName}>
        <Form {...form}>
          <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4">
            {/* Mascota */}
            <FormField
              control={form.control}
              name="animalId"
              render={({ field }) => (
                <FormItem>
                  <FormControl>
                    <AnimalPickerField
                      id="hospitalization-animalId"
                      value={field.value}
                      onChange={field.onChange}
                      options={animalOptions}
                      onSearch={handleSearchAnimals}
                      onRequestCreate={quickAnimal.open}
                      disabled={isSubmitting}
                    />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            {/* Causa: solo ESPERA y OTRO */}
            <FormField
              control={form.control}
              name="cause"
              render={({ field }) => (
                <FormItem>
                  <FormControl>
                    <FloatingLabelSelect
                      id="hospitalization-cause"
                      label="Causa"
                      value={field.value ?? ""} // "" -> null
                      onValueChange={(v) =>
                        field.onChange((v as HospitalizationCause) || null)
                      }
                      options={causeOptionsLimited.map((opt) => ({
                        value: opt.value,
                        label: opt.label,
                      }))}
                      disabled={isSubmitting}
                      emptyMessage="Selecciona una causa"
                    />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            {/* Notas de admisión */}
            <FormField
              control={form.control}
              name="admissionNotes"
              render={({ field }) => (
                <FormItem>
                  <FormControl>
                    <Textarea
                      placeholder="Ej: Observación, terapia de fluidos, etc."
                      {...field}
                    />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />

            <DialogFooter>
              <Button
                type="button"
                variant="outline"
                onClick={() => onOpenChange(false)}
                disabled={isSubmitting}
              >
                Cancelar
              </Button>
              <Button type="submit" disabled={isSubmitting}>
                {isSubmitting ? "Admitiendo..." : "Confirmar Admisión"}
              </Button>
            </DialogFooter>
          </form>
        </Form>
        </div>
      </DialogContent>
    </Dialog>
  );
}
