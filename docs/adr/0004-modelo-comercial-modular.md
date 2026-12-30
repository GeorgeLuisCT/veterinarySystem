# ADR 0004: Modelo comercial modular común de los SaaS de Gaedet («paga solo lo que usas»)

- **Estado:** aceptado (2026-12-20, aprobado por el Responsable)
- **Aplica a:** `VeterinarySystem/veterinarySystem`, `GaedetHardwareStore/gaedet-hardware-store`, `GaedetHotel/gaedet-hotel`.
  No aplica a `sunat-einvoicing-service`.
- **Copia idéntica** en los tres repositorios (veterinaria y hotel: `docs/adr/`; ferretería: `specs/adr/`). Si se cambia, se cambia en los tres.
- Complementa al ADR 0003 (§6, `FeatureGateMap`). En el hotel generaliza su ADR 006 (precios modulares), que sigue vigente en lo que
  no contradiga a este.

## Contexto
Los tres SaaS cobran por suscripción mensual, pero con modelos distintos. El hotel tiene plan base, módulos de capacidad (por tramos o
bloques), de funcionalidad y de consumo, con prorrateo, bajas al fin del período y prueba con todo activado; la veterinaria lo copió. La
ferretería se quedó en un modelo anterior: precio base y módulos de precio fijo con cantidad, sin prorrateo ni bajas programadas, y con
«Multi-sucursal» como módulo y no como capacidad. Ninguno tiene pasarela de pago real (pagos simulados).

Para competir hace falta una entrada barata con lo justo para operar y cumplir la ley, y crecer pagando solo lo que se usa, sin fricción:
el cliente no debe tener que hacer cuentas ni quedarse bloqueado en mitad de la operación.

## Decisiones

### 1. Tres ejes que no se mezclan
1. **Plan base «Esencial»**: lo necesario para operar y lo legal. Nunca se recorta ni se vende por partes.
   - Incluye **1 sede** y **3 usuarios** en los tres productos; en el hotel, además, **hasta 10 habitaciones**.
   - Incluye **un paquete pequeño de comprobantes electrónicos SUNAT: 50 al mes**. El básico ya cumple con lo legal.
2. **Capacidad**: crece con el tamaño del negocio.
   - **Sedes**: precio por sede adicional, en los tres. En la ferretería, «Multi-sucursal» deja de ser un módulo y pasa a esta capacidad.
   - **Usuarios**: en bloques de 5, en los tres. Los usuarios son de la empresa, no de cada sede.
   - **Tamaño propio del producto**: solo donde mide valor. En el hotel son las habitaciones, por tramos (graduado: el precio por unidad
     baja al crecer). La veterinaria y la ferretería no tienen tercer eje.
   - El almacenamiento no se vende como línea aparte (uso justo incluido), salvo en el hotel por los documentos de identidad escaneados.
3. **Módulos**:
   - **De funcionalidad**, a precio fijo mensual:
     - Hotel: tours, lavandería y reportes avanzados.
     - Veterinaria: laboratorio, hospitalización, grooming, trabajo de campo, reservas en línea y reportes avanzados.
     - Ferretería: tienda en línea, reparaciones, garantías y devoluciones, apartados y comisiones.
   - **De consumo, por niveles mensuales**: facturación electrónica SUNAT, por encima de los 50 incluidos, y el asistente donde exista.
     Nunca se cobra por unidad suelta.

### 2. Reglas comunes
- **Prueba gratis de 14 días con todo activado**. Al terminar, el cliente elige su plan; se le propone el que corresponde a lo que ya
  usa.
- **Atajos de armado**: «Esencial», «Recomendado» y «Completo», definidos en el catálogo de cada producto. Se muestran en la web y en la
  pantalla de plan; el cliente parte de uno y ajusta.
- **Descuento por combo**: con 3 o más módulos de funcionalidad activos, un porcentaje configurable sobre esos módulos. Solo cuentan los
  marcados para combo en el catálogo.
- **Pago anual**: descuento equivalente a 2 meses, configurable.
- **Altas al instante y prorrateadas** por los días que quedan del período. **Bajas y reducciones al fin del período**, sin reembolso
  parcial.
- **Límites que no frenan la operación**:
  - Al alcanzar el cupo de usuarios, sedes o habitaciones solo se impide *crear* más, con aviso y botón para ampliar. Nunca se bloquea una
    venta, un check-in, una cita ni un cobro.
  - Al pasar el nivel de comprobantes SUNAT, **la emisión sigue** (es una obligación legal del cliente). Se avisa al 80 % y al 100 %, y
    el período siguiente pasa al nivel que corresponde, con aviso previo. Lo mismo para el asistente, salvo que este sí puede pausarse al
    agotar su cupo.
- **Precios en soles con IGV incluido** a la vista. El comprobante de la suscripción desglosa el IGV.
- **Empresa vencida o suspendida**: entra solo a la pantalla de pago y puede exportar sus datos (ADR 0003 ya lo permite para el admin).

### 3. Implementación común
- **Catálogo en la base de la plataforma**, editable desde el panel del superadmin: plan base, módulos con categoría
  (`feature`/`capacity`/`usage`), modelo de precio (`Flat`, `PerUnit`, `Graduated`, `Levels`), tramos o niveles, recurso o métrica que
  mide, si cuenta para combo, orden y estado. Los cambios de precio aplican a nuevas altas y al próximo período de las existentes, con
  aviso.
- **Un solo cálculo de precio por producto** (`PricingCalculator`). Lo usan la web pública (calculadora), el registro, la pantalla
  «Mi plan», la facturación de la suscripción y el panel. Ninguna pantalla calcula precios por su cuenta. Dinero en `NUMERIC`, redondeo
  HALF_UP a 2 decimales.
- **Bloqueo por módulo** con `FeatureGateMap` en la API (ADR 0003 §6) y su equivalente en el frontend. Cupos de capacidad y consumo con
  un servicio único de límites (`PlanLimitService` o equivalente) que aplica las reglas de §2.
- **Endpoint público** del catálogo y de la cotización (sin sesión), para la calculadora de la web.
- **Pasarela de pago detrás de una interfaz** (`IPaymentGateway`). Hoy la implementación es simulada (flag `Billing:SimulatedPayments` o
  equivalente); la pasarela real se elige en un ADR aparte.
- **Trazabilidad**: alta, baja, cambio de nivel, cambio de precio del catálogo y cobro de la suscripción, como eventos de auditoría
  (ADR 0003 §7).
- Todo lo que mueve dinero se programa con Claude Opus (preferencia del Responsable).

## Alternativas descartadas
- **Planes cerrados (Básico/Pro/Empresa)**: obligan a pagar módulos que no se usan y frenan el crecimiento por un solo módulo.
- **Cobro por comprobante o por transacción**: genera facturas impredecibles; se prefieren niveles mensuales.
- **Usuarios por sede**: obliga a cuentas cruzadas; los usuarios son de la empresa.
- **SUNAT solo como módulo de pago**: el básico no cumpliría con lo legal; se incluyen 50 comprobantes al mes en el plan base.
- **Bloquear la operación al pasar un límite**: castiga al cliente que crece; solo se bloquea crear más capacidad.

## Consecuencias
- **Ferretería** (la que más cambia):
  - «Multi-sucursal» pasa a capacidad de sedes; se agregan usuarios en bloques.
  - SUNAT por niveles, con 50 comprobantes incluidos en el plan base.
  - Prorrateo, bajas al fin del período, prueba de 14 días con todo, descuento por combo y por pago anual.
  - Un solo `PricingCalculator` y el endpoint público de cotización.
- **Veterinaria**: revisar punto por punto contra este ADR. Pendiente: SUNAT incluido en el plan base, niveles de consumo, combo, pago
  anual y límites que no frenan la operación.
- **Hotel**: ajustar el plan base (1 sede, 3 usuarios, 10 habitaciones y 50 comprobantes incluidos), combo, pago anual y la regla de
  SUNAT que no se corta.
- **Los tres**: la web pública muestra la calculadora sobre el endpoint de cotización, y la app tiene la pantalla «Mi plan» con la vista
  previa del prorrateo antes de confirmar.
- **Precios concretos**: se definen en el catálogo de cada producto, no en este ADR.
