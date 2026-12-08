# Plan: web pública y panel de superadmin de la veterinaria (paridad con el hotel)

Objetivo: que la veterinaria tenga lo mismo que el hotel y la ferretería, bajo la arquitectura del ADR 0002: sitio comercial
(`vet.gaedet.com`), app de las clínicas (`vet-app.gaedet.com/<clínica>`) y panel de superadmin (`vet-admin.gaedet.com`).
Referencia funcional: GaedetHotel, `specs/modulo_14_superadmin.md` y `specs/modulo_15_precios_modulares.md`.

Convenciones propias de la veterinaria, que se mantienen al portar: API en `/api/platform/*` para el superadmin y en
`/api/public/*` para lo público, JSON sin sobre `{success,data}`, todo lo de plataforma en el schema `platform` y nada de
columnas `tenant_id` (ADR 0001).

| Fase | Contenido | Estado |
|---|---|---|
| 1. Base de plataforma | Estados de empresa (Trial/Active/Expired/Suspended/Cancelled) con prueba gratis y estado efectivo; enforcement en login y API; datos de contacto y notas; roles Owner/Support; equipo; «mi cuenta» y 2FA TOTP; login de superadmin con límite de intentos; auditoría de plataforma; empresas (lista, detalle, editar, suspender, reactivar, extender prueba, cerrar sesiones, habilitar usuarios, impersonar); dashboard; estado del sistema | hecho |
| 2. Precios modulares | Plan base + catálogo de módulos (capacidad y funcionalidad); lo contratado; contadores de uso; suscripciones con detalle congelado; pagos simulados con comprobante; job de facturación; entitlements; límites (403 `plan_limit`) y módulos por ruta (403 `feature_not_enabled`) | hecho |
| 3. API pública | `GET /api/public/plans`, catálogo de módulos y cotización; `POST /api/public/signup` (crea la clínica en prueba gratis, con límite de intentos) | hecho |
| 4. Panel `vet-admin` | Next.js: login (+2FA), dashboard, empresas y su detalle, planes y módulos, pagos, auditoría, equipo, mi cuenta, sistema | hecho |
| 5. Web pública `vet` | Next.js: inicio, funcionalidades, precios (calculadora), registro, contacto, términos y privacidad | hecho |
| 6. App de la clínica | Facturación (`/<clínica>/dashboard/billing`), activar plan, candados por módulo, avisos de límite | pospuesta (etapa posterior) |
| 7. Despliegue | docker-compose (3 frontends), Nginx por host, README | al final, cuando todo esté listo |
| 8. Ferretería y hotel | Alinear sus URLs al ADR 0002 (ver ese documento) | hecho (falta push y DNS al desplegar) |
