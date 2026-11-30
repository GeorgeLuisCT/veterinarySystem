import { notFound } from "next/navigation";
import { normalizeTenant } from "@/services/tenant";

/**
 * Todo lo de una clínica vive bajo `/<empresa>`: portal público (`/coryvet`), login (`/coryvet/login`) y la app
 * (`/coryvet/dashboard`). Un primer segmento que no puede ser una empresa (reservado o mal formado) es un 404.
 */
export default async function TenantLayout({
  children,
  params,
}: {
  children: React.ReactNode;
  params: Promise<{ empresa: string }>;
}) {
  const { empresa } = await params;
  if (normalizeTenant(empresa) !== empresa) notFound();
  return children;
}
