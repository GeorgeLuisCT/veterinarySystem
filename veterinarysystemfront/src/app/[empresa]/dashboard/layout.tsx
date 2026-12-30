export const dynamic = "force-dynamic";

import { redirect } from "next/navigation";
import { getImpersonatedBy, getUserInfo } from "@/services/api-server";
import { withTenant } from "@/services/tenant";
import { UserProvider } from "@/context/user-context";
import { PreferencesProvider } from "@/context/preferences-context";
import { CatalogsProvider } from "@/context/catalogs-context";
import DashboardContent from "./dashboard-content";

export default async function DashboardLayout({
  children,
  params,
}: {
  children: React.ReactNode;
  params: Promise<{ empresa: string }>;
}) {
  const { empresa } = await params;
  const loginUrl = withTenant("/login", empresa);

  let userInfo;
  try {
    // Envía la empresa de la URL: si no es la del token, el backend responde 403 y se vuelve al login de esta clínica.
    userInfo = await getUserInfo(empresa);
  } catch (error) {
    console.error("Error fetching user info:", error);
    redirect(loginUrl);
  }

  // Sin sucursal seleccionada no se puede trabajar: el login la pide.
  if (!userInfo.selectedBranch) redirect(loginUrl);

  const impersonatedBy = await getImpersonatedBy();

  return (
    <UserProvider initialUser={userInfo}>
      <PreferencesProvider>
        <CatalogsProvider>
          <DashboardContent impersonatedBy={impersonatedBy}>{children}</DashboardContent>
        </CatalogsProvider>
      </PreferencesProvider>
    </UserProvider>
  );
}
