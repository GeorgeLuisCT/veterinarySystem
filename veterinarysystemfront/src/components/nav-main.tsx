"use client";

import { useEffect, useState } from "react";
import { usePathname, useRouter } from "@/lib/navigation";
import Link from "@/lib/tenant-link";
import { ChevronRight, Loader2 } from "lucide-react";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import {
  SidebarGroup,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarMenuSub,
  SidebarMenuSubButton,
  SidebarMenuSubItem,
} from "@/components/ui/sidebar";
import { useUser } from "@/context/user-context";
import { navigationConfig } from "@/config/navigation";
import { RoleName } from "@/enums/role-name";
import { useSidebar } from "@/components/ui/sidebar";
import { usePref } from "@/context/preferences-context";
import { PREF } from "@/config/preferences";

export function NavMain({
  mainTitle,
  items,
}: {
  mainTitle: string;
  items: typeof navigationConfig.navMain;
}) {
  const pathname = usePathname();
  const router = useRouter();
  const [loadingUrl, setLoadingUrl] = useState<string | null>(null);
  const [wasNavigated, setWasNavigated] = useState(false);
  const { userInfo } = useUser();
  const { isMobile, setOpenMobile } = useSidebar();

  useEffect(() => {
    if (wasNavigated) {
      setLoadingUrl(null);
      if (isMobile) setOpenMobile(false);
      setWasNavigated(false);
    }
  }, [pathname, wasNavigated, isMobile, setOpenMobile]);

  const userRoles = userInfo?.roles || [];
  // Preferencia de la sucursal: módulos que no se usan aquí no aparecen en el menú (los permisos no cambian).
  const hiddenModules = usePref(PREF.hiddenModules);

  const filteredItems = items
    .filter((section) => !("key" in section && hiddenModules.includes(section.key as string)))
    .filter((section) => section.rolesAllowed.some((role) => userRoles.includes(role as RoleName)))
    .map((section) => {
      const childItems =
        section.items?.filter((subItem) =>
          subItem.rolesAllowed.some((role) => userRoles.includes(role as RoleName))
        ) ?? [];
      return {
        ...section,
        items: childItems,
        hasChildren: childItems.length > 0,
        isActive: pathname.startsWith(section.url),
      };
    });

  return (
    <SidebarGroup>
      <SidebarGroupLabel>{mainTitle}</SidebarGroupLabel>
      <SidebarMenu>
        {filteredItems.map((item) =>
          item.hasChildren ? (
            <Collapsible
              key={item.title}
              asChild
              defaultOpen={item.isActive}
              className="group/collapsible"
            >
              <SidebarMenuItem>
                <CollapsibleTrigger asChild>
                  <SidebarMenuButton tooltip={item.title}>
                    {loadingUrl === item.url ? (
                      <Loader2 className="animate-spin mr-2" />
                    ) : (
                      item.icon && <item.icon />
                    )}
                    <span>{item.title}</span>
                    <ChevronRight className="ml-auto transition-transform duration-200 group-data-[state=open]/collapsible:rotate-90" />
                  </SidebarMenuButton>
                </CollapsibleTrigger>
                <CollapsibleContent>
                  <SidebarMenuSub>
                    {item.items.map((subItem) => (
                      <SidebarMenuSubItem key={subItem.title}>
                        <SidebarMenuSubButton asChild>
                          <Link
                            href={subItem.url}
                            onClick={(e) => {
                              e.preventDefault();
                              setLoadingUrl(subItem.url);
                              setWasNavigated(true);
                              router.push(subItem.url);
                            }}
                          >
                            {loadingUrl === subItem.url ? (
                              <Loader2 className="animate-spin mr-2" />
                            ) : null}
                            {subItem.title}
                          </Link>
                        </SidebarMenuSubButton>
                      </SidebarMenuSubItem>
                    ))}
                  </SidebarMenuSub>
                </CollapsibleContent>
              </SidebarMenuItem>
            </Collapsible>
          ) : (
            <SidebarMenuItem key={item.title}>
              <SidebarMenuButton asChild tooltip={item.title}>
                <Link
                  href={item.url}
                  onClick={(e) => {
                    e.preventDefault();
                    setLoadingUrl(item.url);
                    setWasNavigated(true);
                    router.push(item.url);
                  }}
                  className="flex items-center"
                >
                  {loadingUrl === item.url ? (
                    <Loader2 className="animate-spin mr-2" />
                  ) : (
                    item.icon && <item.icon />
                  )}
                  <span>{item.title}</span>
                  <ChevronRight className="ml-auto opacity-70 group-hover:opacity-100 transition-opacity duration-150" />
                </Link>
              </SidebarMenuButton>
            </SidebarMenuItem>
          )
        )}
      </SidebarMenu>
    </SidebarGroup>
  );
}
