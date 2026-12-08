"use client";

import { ShieldAlert } from "lucide-react";
import { usePathname, useRouter } from "@/lib/navigation";
import { AppSidebar } from "@/components/app-sidebar";
import { clearSessionToken } from "@/services/session";
import {
  Breadcrumb,
  BreadcrumbItem,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from "@/components/ui/breadcrumb";
import { Separator } from "@/components/ui/separator";
import { SidebarInset, SidebarProvider, SidebarTrigger } from "@/components/ui/sidebar";
import { ThemeToggle } from "@/components/theme-toggle";
import { breadcrumbMap } from "@/config/navigation";

export default function DashboardContent({
  children,
  impersonatedBy,
}: {
  children: React.ReactNode;
  impersonatedBy?: string | null;
}) {
  const pathname = usePathname();
  const router = useRouter();
  // Rutas anidadas (detalle, sub-pantallas) heredan el breadcrumb de la ruta padre más específica.
  const matchedKey = Object.keys(breadcrumbMap)
    .filter((key) => pathname === key || pathname.startsWith(key + "/"))
    .sort((a, b) => b.length - a.length)[0];
  const breadcrumb = (matchedKey && breadcrumbMap[matchedKey]) || { title: "Dashboard" };

  return (
    <SidebarProvider>
      <AppSidebar />
      <SidebarInset>
        {impersonatedBy && (
          <div
            role="status"
            className="flex flex-wrap items-center justify-between gap-2 border-b border-warning/30 bg-warning-soft px-4 py-2 text-xs text-warning-strong"
          >
            <div className="flex items-center gap-2 font-medium">
              <ShieldAlert className="h-4 w-4 shrink-0" aria-hidden="true" />
              <span>
                Sesión de soporte activa ({impersonatedBy}). Las acciones se realizan como el
                administrador de esta clínica.
              </span>
            </div>
            <button
              type="button"
              onClick={() => {
                clearSessionToken();
                router.push("/login");
              }}
              className="cursor-pointer rounded-md border border-warning/40 bg-background/80 px-2.5 py-1 font-medium text-foreground hover:bg-background"
            >
              Salir de soporte
            </button>
          </div>
        )}
        <header className="flex h-16 shrink-0 items-center gap-2 px-4">
          <div className="flex items-center gap-2">
            <SidebarTrigger className="-ml-1" />
            <Separator orientation="vertical" className="mr-2 h-4" />
            <Breadcrumb>
              <BreadcrumbList>
                <BreadcrumbItem>
                  <BreadcrumbPage>{breadcrumb.title}</BreadcrumbPage>
                </BreadcrumbItem>
                {breadcrumb.subtitle && (
                  <>
                    <BreadcrumbSeparator />
                    <BreadcrumbItem>
                      <BreadcrumbPage>{breadcrumb.subtitle}</BreadcrumbPage>
                    </BreadcrumbItem>
                  </>
                )}
              </BreadcrumbList>
            </Breadcrumb>
          </div>
          <div className="ml-auto flex items-center gap-4">
            <ThemeToggle />
          </div>
        </header>
        <div className="flex flex-1 flex-col gap-4 p-0 pt-0">{children}</div>
      </SidebarInset>
    </SidebarProvider>
  );
}
