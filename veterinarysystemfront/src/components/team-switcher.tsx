"use client";

import { hasId, NIL_UUID } from "@/lib/ids";
import * as React from "react";
import { Building, Check, ChevronsUpDown, Plus } from "lucide-react";

import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { useUser } from "@/context/user-context";
import { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";
import { selectBranch } from "@/app/[empresa]/dashboard/branche/services/select-branch";
import { hasAny, PERM } from "@/config/permissions";
import { canOfferAllBranches, supportsAllBranches } from "@/config/consolidated-views";
import { usePathname } from "@/lib/navigation";
import { toast } from "sonner";

export function TeamSwitcher({
}: {
  teams: {
    name: string;
    logo: React.ElementType;
    plan: string;
  }[];
}) {
  const { isMobile } = useSidebar();
  const { userInfo, setUserInfo } = useUser();

  const pathname = usePathname();
  const selectedBranch = userInfo?.selectedBranch;
  const inAllBranches = !!selectedBranch && !hasId(selectedBranch.id);
  const revertedFor = React.useRef<string | null>(null);

  // Antes: administrador o gerente. Son los roles semilla con «preferencias de la sucursal» (gestionan sedes).
  // Ahora además: más de una sucursal y una pantalla cuyo backend admite el consolidado (config/consolidated-views).
  const canViewAllBranches = canOfferAllBranches({
    allowedByPermission: hasAny(userInfo?.permissions, [PERM.settingsBranch, PERM.branchesManage]),
    branchCount: userInfo?.branches?.length ?? 0,
    pathname,
  });

  // Si se llega a una pantalla que exige sucursal estando en «Todas las sucursales», se vuelve a la primera sede.
  React.useEffect(() => {
    if (!inAllBranches || !userInfo || supportsAllBranches(pathname)) return;
    const first = userInfo.branches?.[0];
    if (!first || revertedFor.current === pathname) return;
    revertedFor.current = pathname;
    void (async () => {
      try {
        await selectBranch(first.id);
        setUserInfo({ ...userInfo, selectedBranch: first });
        toast.info(`Esta pantalla trabaja con una sucursal: se cambió a ${first.name}.`);
      } catch (error) {
        console.error("Error al volver a una sucursal:", error);
      }
    })();
  }, [inAllBranches, pathname, userInfo, setUserInfo]);

  if (!selectedBranch) {
    return null;
  }

  const handleSelectBranch = async (branch: BranchResponse) => {
    try {
      await selectBranch(branch.id || NIL_UUID);

      if (userInfo) {
        const updatedUser = {
          ...userInfo,
          selectedBranch: branch,
        };
        
        setUserInfo(updatedUser);
      }
    } catch (error) {
      console.error("Error al seleccionar la sucursal:", error);
    }
  };

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <SidebarMenuButton
              size="lg"
              className="data-[state=open]:bg-sidebar-accent data-[state=open]:text-sidebar-accent-foreground"
            >
              <div className="bg-sidebar-primary text-sidebar-primary-foreground flex aspect-square size-8 items-center justify-center rounded-lg">
                <Building className="size-4" />
              </div>
              <div className="grid flex-1 text-left text-sm leading-tight">
                <span className="truncate font-medium">{userInfo?.companyName}</span>
                <span className="truncate text-xs">{selectedBranch?.name}</span>
              </div>
              <ChevronsUpDown className="ml-auto" />
            </SidebarMenuButton>
          </DropdownMenuTrigger>
          <DropdownMenuContent
            className="w-(--radix-dropdown-menu-trigger-width) min-w-56 rounded-lg"
            align="start"
            side={isMobile ? "bottom" : "right"}
            sideOffset={4}
          >
            <DropdownMenuLabel className="text-muted-foreground text-xs">
              Selecciona tu sucursal
            </DropdownMenuLabel>

            {userInfo?.branches.map((branch) => {
              const isSelected = selectedBranch?.id === branch.id;
              return (
                <DropdownMenuItem
                  key={branch.id}
                  onClick={() => handleSelectBranch(branch)}
                  className={`gap-2 p-2 ${isSelected ? "bg-muted font-semibold" : ""}`}
                >
                  <Building className="size-4 text-muted-foreground" />
                  {branch.name}
                  {isSelected && <Check className="ml-auto size-4" />}
                </DropdownMenuItem>
              );
            })}

            {canViewAllBranches && (
              <>
                <DropdownMenuSeparator />
                <DropdownMenuItem
                  onClick={() => handleSelectBranch({ id: "", name: "Todas las sucursales" } as BranchResponse)}
                  className={`gap-2 p-2 ${!hasId(selectedBranch?.id) ? "bg-muted text-primary font-semibold" : "text-primary"
                    }`}
                >
                  <Building className="size-4" />
                  Todas las sucursales
                  {!hasId(selectedBranch?.id) && <Check className="ml-auto size-4" />}
                </DropdownMenuItem>
              </>
            )}

            <DropdownMenuSeparator />

            <DropdownMenuItem className="gap-2 p-2">
              <div className="bg-background flex size-6 items-center justify-center rounded-md border">
                <Plus className="size-4" />
              </div>
              <div className="text-muted-foreground font-medium">Añadir sucursal</div>
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  );
}