import { redirect } from "next/navigation";
import { withTenant } from "@/services/tenant";

/** Se movió a Configuración; la ruta se mantiene para enlaces y marcadores antiguos. */
export default async function MovedPage({ params }: { params: Promise<{ empresa: string }> }) {
  const { empresa } = await params;
  redirect(withTenant("/dashboard/settings/clinical-catalog", empresa));
}
