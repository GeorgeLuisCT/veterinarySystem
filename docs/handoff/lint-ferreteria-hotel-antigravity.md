# Encargo: dejar el lint en verde en la ferretería y el hotel

Solo estos dos repositorios (no tocar la veterinaria salvo para escribir el resultado):
- Ferretería: `/home/george/Desktop/SoftwareProyects/GaedetHardwareStore/gaedet-hardware-store`, rama `feat/dotnet-migration`.
- Hotel: `/home/george/Desktop/SoftwareProyects/GaedetHotel/gaedet-hotel`, rama `dev/claude-tenancy`. Hay archivos sin seguimiento
  (`qa/`, `req/`, `.workbench/`, `.claude/...`, `backend/tools/__pycache__/`): no tocarlos ni incluirlos en commits (`git add` con rutas concretas).

Reglas: no cambiar de rama, no hacer push, no desplegar. Commits pequeños, uno por frontend, en español al estilo de cada repositorio.
No cambiar comportamiento: son arreglos de calidad de código. Si para cumplir una regla hay que cambiar lógica de forma no trivial,
preferir el arreglo correcto y anotarlo; **no** silenciar reglas con `eslint-disable` salvo caso justificado (anotar cuál y por qué),
y no apagar reglas en la configuración para "pasar".

## Ferretería (4 frontends: `frontend`, `storefront-frontend`, `admin-frontend`, `marketing-frontend`)
Después de la subida a ESLint 9 + `eslint-config-next` 16 (commit `453aae5`) hay errores: unos 24 en `frontend`, 4 en `storefront-frontend`,
4 en `admin-frontend` y 1 en `marketing-frontend` (`react-hooks/set-state-in-effect`, `react-hooks/purity` en `sidebar.tsx`,
`@typescript-eslint/no-require-imports` en `tailwind.config.ts`, y otros). Correr `npm run lint` en cada uno, corregirlos todos y también
las advertencias si son pocas y seguras.
- `set-state-in-effect`: usar el patrón que recomienda React (estado derivado, inicializador de `useState`, `useSyncExternalStore` para
  `localStorage`/`window`, o key para reiniciar), no envolver en `setTimeout`.
- `purity` en `sidebar.tsx` (p. ej. `Math.random()` en render): mover a `useState(() => …)` o un valor fijo.
- `tailwind.config.ts` con `require`: pasar a `import`.
- Ojo con los binarios: los `node_modules` pueden ser de musl (instalados en `node:24-alpine`); si `next build` nativo falla, construir
  dentro de `node:24-alpine` como en la fase 8a, y dejar los archivos con dueño 1000.

## Hotel (`frontend`, `frontend-admin`, `frontend-public`)
- `frontend-admin` y `frontend-public` no tienen configuración de ESLint (`next lint` pide configurarla de forma interactiva). Agregarla
  igual que la de `frontend` del mismo repositorio (mismo formato y reglas) para que `npm run lint` corra sin preguntar, y corregir lo que
  salga.
- `frontend`: el aviso `@next/next/no-img-element` en `src/app/[hotel]/(dashboard)/invoicing/[id]/print/page.tsx`; si es la página de
  impresión con un logo de URL externa o data URI, está bien usar `eslint-disable-next-line` con el motivo; si no, `next/image`.

## Verificar
En los 7 frontends: `npm run lint` con 0 errores (y 0 advertencias si fue posible), `npx tsc --noEmit` y `npm run build` sin errores;
en la ferretería, también `npm run test` de `frontend` (Vitest). Al terminar, los archivos con dueño 1000.

## Al terminar
Escribir `/home/george/Desktop/SoftwareProyects/VeterinarySystem/veterinarySystem/docs/handoff/lint-ferreteria-hotel-resultado.md`
(antes y después por frontend, qué se cambió, `eslint-disable` usados con su motivo, commits).
