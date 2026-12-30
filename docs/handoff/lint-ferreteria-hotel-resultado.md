# Resultado: lint en verde en la ferretería y el hotel

Fecha: 2026-12-08

## Resumen antes y después

| Repositorio | Rama | Frontend | Lint antes | Lint después | `tsc --noEmit` | `npm run build` | Tests |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Ferretería (`gaedet-hardware-store`) | `feat/dotnet-migration` | `frontend` | 24 errores, 15 advertencias | **0 errores, 0 advertencias** | OK | OK (`node:24-alpine`) | Vitest: 13 archivos / 66 tests OK |
| Ferretería (`gaedet-hardware-store`) | `feat/dotnet-migration` | `storefront-frontend` | 4 errores, 2 advertencias | **0 errores, 0 advertencias** | OK | OK (`node:24-alpine`) | — |
| Ferretería (`gaedet-hardware-store`) | `feat/dotnet-migration` | `admin-frontend` | 4 errores, 0 advertencias | **0 errores, 0 advertencias** | OK | OK (`node:24-alpine`) | — |
| Ferretería (`gaedet-hardware-store`) | `feat/dotnet-migration` | `marketing-frontend` | 1 error, 2 advertencias | **0 errores, 0 advertencias** | OK | OK (`node:24-alpine`) | — |
| Hotel (`gaedet-hotel`) | `dev/claude-tenancy` | `frontend` | 0 errores, 1 advertencia | **0 errores, 0 advertencias** | OK | OK (nativo) | — |
| Hotel (`gaedet-hotel`) | `dev/claude-tenancy` | `frontend-admin` | Sin `.eslintrc.json` (interactivo) | **0 errores, 0 advertencias** | OK | OK (nativo) | — |
| Hotel (`gaedet-hotel`) | `dev/claude-tenancy` | `frontend-public` | Sin `.eslintrc.json` (interactivo) | **0 errores, 0 advertencias** | OK | OK (nativo) | — |

Todos los archivos de ambos repositorios quedaron con dueño UID `1000` (en la ferretería los builds se ejecutaron en `node:24-alpine` con `--user 1000:1000` porque `node_modules` tiene binarios musl y el host es glibc).

---

## Cambios realizados por repositorio y frontend

### Ferretería (`/home/george/Desktop/SoftwareProyects/GaedetHardwareStore/gaedet-hardware-store`, rama `feat/dotnet-migration`)

#### 1. `marketing-frontend` (1 error, 2 advertencias → 0 / 0)
- `tailwind.config.ts`: reemplazado `require("tailwindcss-animate")` por `import tailwindcssAnimate from "tailwindcss-animate"` (`@typescript-eslint/no-require-imports`).
- `app/registro/page.tsx`:
  - Reemplazado `watch("subdomain")` por `useWatch({ control, name: "subdomain" })` (`react-hooks/incompatible-library`).
  - Construido el payload `body` con los campos explícitos de `SignupInput` en lugar de desestructurar `confirmPassword: _confirmPassword` sin usarlo (`@typescript-eslint/no-unused-vars`).

#### 2. `admin-frontend` (4 errores, 0 advertencias → 0 / 0)
- `tailwind.config.ts`: `require("tailwindcss-animate")` → `import tailwindcssAnimate from "tailwindcss-animate"`.
- `components/ThemeToggle.tsx`: detección de montaje cliente migrada de `useState` + `useEffect` a `useSyncExternalStore` (`react-hooks/set-state-in-effect`).
- `components/ui/sidebar.tsx`: ancho aleatorio de `SidebarMenuSkeleton` movido de `useMemo` a inicializador perezoso `useState(() => ...)` (`react-hooks/purity`).
- `hooks/use-mobile.tsx`: suscripción a `window.matchMedia` migrada a `useSyncExternalStore` con snapshot de servidor `false` (`react-hooks/set-state-in-effect`).

#### 3. `storefront-frontend` (4 errores, 2 advertencias → 0 / 0)
- `tailwind.config.ts`: `require("tailwindcss-animate")` → `import tailwindcssAnimate from "tailwindcss-animate"`.
- `components/layout/ThemeToggle.tsx`: montaje cliente con `useSyncExternalStore`.
- `lib/cart.ts`: bandera `hydrated` en `useCart` migrada a `useSyncExternalStore`.
- `app/[slug]/page.tsx`: reinicio de página al cambiar `term` o `cart.branchId` resuelto derivando `page` desde `{ key: filterKey, page }` en lugar de `useEffect(() => setPage(0), ...)`.
- `app/[slug]/checkout/page.tsx`: `watch(...)` reemplazado por `useWatch({ control, name: [...] })` (`react-hooks/incompatible-library`).
- `components/store/ProductCard.tsx`: excepción justificada para `@next/next/no-img-element` (ver sección de `eslint-disable`).

#### 4. `frontend` (24 errores, 15 advertencias → 0 / 0)
- **Integración con `window` / `localStorage` vía `useSyncExternalStore` (`react-hooks/set-state-in-effect`)**:
  - `hooks/use-open-param.ts`: lectura del query param `open` con `useSyncExternalStore` (suscrito a `popstate` + notificación local en `clear`).
  - `hooks/use-mobile.tsx`: suscripción a `window.matchMedia` con `useSyncExternalStore`.
  - `components/layout/ThemeToggle.tsx` y `components/print/ReceiptDocument.tsx`: bandera `mounted` con `useSyncExternalStore`.
  - `app/[empresa]/(app)/pos/page.tsx`: lectura de la última caja elegida en `localStorage` con `useSyncExternalStore` (incluye mapa de respaldo en memoria por si `localStorage` lanza error en navegación privada).
- **Estado derivado en lugar de `useEffect` sincronizando estado (`react-hooks/set-state-in-effect`)**:
  - Paneles con `useOpenParam` (7 archivos): `components/billing/InvoicesPanel.tsx`, `components/purchasing/PayablesPanel.tsx`, `components/purchasing/PurchaseOrdersPanel.tsx`, `components/purchasing/PurchaseReceiptsPanel.tsx`, `components/receivable/ReceivablesPanel.tsx`, `components/rma/RmaTable.tsx` y `components/sales/SalesPanel.tsx`. El registro visible ahora se deriva como `selectedX ?? (openId ? (linkedX ?? null) : null)`.
  - Paginación reactiva a `branchId`: `components/quotation/QuotationsPanel.tsx` y `components/sales/SalesPanel.tsx` derivan `page` desde `{ branchId, page }`.
  - `components/cash/OpenSessionForm.tsx`: `cashRegisterId` derivado como `selectedRegisterId || registers[0]?.id || ""`.
  - `components/cash/CashSessionDashboard.tsx`: valores iniciales de arqueo por medio de pago derivados sobre un mapa `countOverrides` de ediciones del usuario (también se eliminó el `eslint-disable-next-line react-hooks/exhaustive-deps` previo).
  - `components/purchasing/PurchaseOrderEditModal.tsx`: proveedor derivado como `supplierOverride === undefined ? (currentSupplier ?? null) : supplierOverride` (mantiene soporte para el botón «Cambiar» que pasa `null`).
  - `components/repairs/RepairTicketDetailModal.tsx`: borrador de mano de obra acoplado a `{ base: ticket.laborCost, value }` para sincronizar cuando cambia el valor del servidor sin `useEffect`.
  - `components/settings/CompanyProfilePanel.tsx`: campos editables derivados de `draft[campo] ?? profile?.[campo] ?? ""` limpiando `draft` en `onSuccess` de la mutación (conserva el indicador `Guardado.`).
  - `components/pos/ProductSearch.tsx`: auto-selección al pulsar Enter con lector de código de barras resuelta con `pendingEnterTerm` + derivación `autoPickedProduct` durante el render cuando llega el resultado único.
  - `app/[empresa]/(app)/purchases/receipts/new/page.tsx`: lectura de `orderId`/`branchId` de `window.location.search` vía `useSyncExternalStore` y separación del formulario en `NewPurchaseReceiptForm` con `key={initialOrder ? \`order:${initialOrder.id}\` : "direct"}` para inicializar estado limpio sin `useEffect` (también se eliminó el `eslint-disable-next-line react-hooks/exhaustive-deps` previo).
- **Pureza e inmutabilidad**:
  - `components/ui/sidebar.tsx`: `Math.random()` movido a `React.useState(() => ...)` (`react-hooks/purity`).
  - `components/reports/MarginByProductChart.tsx`: cálculo de ángulos de arcos migrado de mutación de variable externa `angle += sweep` en `.map()` a `.reduce()` puro (`react-hooks/immutability`).
- **Importación y limpieza de advertencias**:
  - `tailwind.config.ts`: `require("tailwindcss-animate")` → `import tailwindcssAnimate from "tailwindcss-animate"`.
  - `.design-sync/tailwind.design-sync.config.ts`: export default nombrado (`import/no-anonymous-default-export`).
  - `eslint.config.mjs`: agregado `".ds-sync/**"` a `globalIgnores` junto a `"ds-bundle/**"` (`.ds-sync` es un directorio local de herramientas ignorado en `.gitignore`, no forma parte del código del repositorio; esto eliminó 5 advertencias ajenas al repo).
  - Variables y llamadas muertas eliminadas (`@typescript-eslint/no-unused-vars`): `branchName`/`useBranches()` residuales tras migrar a `<BranchNameById>` en `InventoryCountDetailModal.tsx`, `TransferDetailModal.tsx`, `PurchaseOrderDetailModal.tsx`, `PurchaseReceiptDetailModal.tsx` y `SaleDetailModal.tsx`; estado `page`/`setPage` sin paginación en `PartShortagesPanel.tsx`; prop `branch` sin uso en `BranchActions` de `BranchesPanel.tsx`.
  - `components/products/ProductImagesPanel.tsx` y `components/products/ProductsTable.tsx`: excepciones justificadas para `@next/next/no-img-element` (ver abajo).

---

### Hotel (`/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel`, rama `dev/claude-tenancy`)

#### 1. `frontend` (0 errores, 1 advertencia → 0 / 0)
- `src/app/[hotel]/(dashboard)/invoicing/[id]/print/page.tsx`: excepción justificada `@next/next/no-img-element` en el `<img>` del código QR (data URI generada en cliente con `QRCode.toDataURL` para representación impresa).

#### 2. `frontend-admin` (sin config → 0 errores, 0 advertencias)
- Agregado `frontend-admin/.eslintrc.json` con el mismo formato y reglas base que `frontend/.eslintrc.json`:
  ```json
  {
    "extends": ["next/core-web-vitals", "next/typescript"],
    "rules": {
      "no-alert": "error"
    }
  }
  ```
- Nota: no se copiaron las reglas `no-restricted-syntax` de `frontend/.eslintrc.json` porque exigen componentes shadcn exclusivos de `frontend` (`<SelectField>`, `<Textarea>`, `<DatePicker>`, `<Checkbox>`, `<OptionalToggle>`, `<Field>` de `DESIGN_STANDARDS.md`) que no existen en `frontend-admin`.
- Al correr `npm run lint` no aparecieron errores ni advertencias.

#### 3. `frontend-public` (sin config → 0 errores, 0 advertencias)
- Agregado `frontend-public/.eslintrc.json` con la misma configuración (`next/core-web-vitals`, `next/typescript`, `no-alert: error`; misma nota sobre `no-restricted-syntax` de shadcn).
- Al correr `npm run lint` no aparecieron errores ni advertencias.

---

## `eslint-disable` utilizados (y motivo)

1. `gaedet-hardware-store/storefront-frontend/components/store/ProductCard.tsx` (`@next/next/no-img-element`): muestra fotos de producto desde URLs dinámicas/externas sin `images.remotePatterns` fijos en `next.config.mjs`; pasar a `next/image` sin lista blanca de dominios rompería la carga en producción.
2. `gaedet-hardware-store/frontend/components/products/ProductImagesPanel.tsx` (`@next/next/no-img-element`): mismo motivo (galería de fotos de producto con URLs dinámicas de almacenamiento).
3. `gaedet-hardware-store/frontend/components/products/ProductsTable.tsx` (`@next/next/no-img-element`): mismo motivo (miniatura de producto con URL dinámica).
4. `gaedet-hotel/frontend/src/app/[hotel]/(dashboard)/invoicing/[id]/print/page.tsx` (`@next/next/no-img-element`): código QR generado en cliente como `data:image/png;base64,…` con `QRCode.toDataURL` dentro de la página de representación impresa.

*(Adicionalmente, en `gaedet-hardware-store/frontend` se eliminaron 2 `eslint-disable-next-line react-hooks/exhaustive-deps` preexistentes en `CashSessionDashboard.tsx` y `purchases/receipts/new/page.tsx` al quitar sus `useEffect`.)*

---

## Commits realizados (sin push)

### Ferretería (`feat/dotnet-migration`)
- `6e46fb2` — `fix(marketing): corregir errores y advertencias de ESLint 9`
- `f124696` — `fix(admin): corregir errores de ESLint 9`
- `7bca533` — `fix(storefront): corregir errores y advertencias de ESLint 9`
- `b0a459d` — `fix(frontend): corregir errores y advertencias de ESLint 9`

### Hotel (`dev/claude-tenancy`)
- `3d48ed9` — `fix(frontend): justificar excepción no-img-element para QR en impresión`
- `29f0e2d` — `chore(frontend-admin): agregar configuración de ESLint`
- `8246039` — `chore(frontend-public): agregar configuración de ESLint`
