"use client";

import { forwardRef, type ComponentProps } from "react";
import NextLink from "next/link";
import { useTenant, withTenant } from "@/lib/navigation";

type Props = ComponentProps<typeof NextLink>;

/** `next/link` que resuelve las rutas absolutas dentro de la clínica actual (`/dashboard` → `/coryvet/dashboard`). */
const Link = forwardRef<HTMLAnchorElement, Props>(function TenantLink({ href, ...rest }, ref) {
  const tenant = useTenant();
  const resolved =
    typeof href === "string"
      ? withTenant(href, tenant)
      : { ...href, pathname: href.pathname ? withTenant(href.pathname, tenant) : href.pathname };
  return <NextLink ref={ref} href={resolved} {...rest} />;
});

export default Link;
