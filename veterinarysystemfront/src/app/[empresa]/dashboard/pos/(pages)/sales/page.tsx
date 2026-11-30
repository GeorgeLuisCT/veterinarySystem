import { redirect } from "next/navigation";
import { withTenant } from "@/services/tenant";

export default async function PosIndexPage({ params }: { params: Promise<{ empresa: string }> }) {
  const { empresa } = await params;
  redirect(withTenant("/dashboard/pos/new", empresa));
}
