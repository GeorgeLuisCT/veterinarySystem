import {
  BarChart3,
  Boxes,
  Building2,
  CalendarDays,
  FileHeart,
  FlaskConical,
  Globe,
  Hospital,
  MapPin,
  PiggyBank,
  Scissors,
  ShoppingCart,
  Stethoscope,
  Users,
  Wallet,
  type LucideIcon,
} from 'lucide-react'

export interface FeatureItem {
  id: string
  title: string
  summary: string
  icon: LucideIcon
  /** Código del módulo en el catálogo si se vende aparte; omitir si viene en el plan base. */
  addonCode?: string
  paragraphs: string[]
  capabilities: string[]
  note?: string
}

export interface FeatureGroup {
  id: string
  title: string
  description: string
  features: FeatureItem[]
}

/**
 * Inventario real de lo que la app de Gaedet Vet hace HOY (ver `veterinarysystemfront/src/config/navigation.ts`,
 * `settings.ts`, rutas de `[empresa]/dashboard` y portal público en `app/landing`).
 */
export const FEATURE_GROUPS: FeatureGroup[] = [
  {
    id: 'recepcion-clinica',
    title: 'Recepción y clínica',
    description: 'Del ingreso en recepción hasta el seguimiento clínico completo de cada mascota.',
    features: [
      {
        id: 'agenda-recordatorios',
        title: 'Agenda, recepción y recordatorios',
        summary: 'Calendario de citas, cola de atenciones en recepción y recordatorios de controles.',
        icon: CalendarDays,
        paragraphs: [
          'Organiza la agenda diaria por sucursal y profesional. Desde recepción ves quién llegó, pasas la atención a consultorio, peluquería o quirófano, y programas recordatorios para vacunas, desparasitaciones o controles.',
        ],
        capabilities: [
          'Calendario de citas por día y semana',
          'Cola de recepción y seguimiento de atenciones en curso',
          'Recordatorios automáticos y manuales vinculados al paciente',
          'Duración de citas y preferencias configurables',
        ],
      },
      {
        id: 'clientes-pacientes',
        title: 'Clientes y pacientes',
        summary: 'Directorio de propietarios y fichas clínicas de cada mascota.',
        icon: Users,
        paragraphs: [
          'Registra a cada cliente con su tipo y número de documento, teléfonos y correo, junto a todas sus mascotas con especie, raza, sexo y foto.',
        ],
        capabilities: [
          'Búsqueda rápida por cliente, documento o mascota',
          'Catálogos editables de especies, razas y datos clínicos',
          'Historial completo accesible desde la ficha del paciente',
          'Relación directa con ventas, citas y portal del cliente',
        ],
      },
      {
        id: 'historia-consultorio',
        title: 'Historia clínica y consultorio',
        summary: 'Consultas, diagnósticos, recetas, plantillas y planes de salud.',
        icon: Stethoscope,
        paragraphs: [
          'El veterinario registra motivo de consulta, examen clínico, diagnóstico, tratamientos y medicamentos aplicados desde una sola pantalla conectada al inventario y a la venta.',
        ],
        capabilities: [
          'Historia clínica unificada por mascota en línea de tiempo',
          'Atención en consultorio con servicios clínicos y productos',
          'Plantillas de recetas para emitir indicaciones más rápido',
          'Catálogo clínico de servicios y planes de salud preventivos',
        ],
      },
      {
        id: 'laboratorio',
        title: 'Laboratorio clínico',
        summary: 'Catálogo de exámenes, solicitudes desde consulta y registro de resultados.',
        icon: FlaskConical,
        addonCode: 'laboratory',
        paragraphs: [
          'Gestiona el flujo completo de exámenes de laboratorio: define tus pruebas y parámetros, solicita análisis desde el consultorio y registra resultados directamente en la historia del paciente.',
        ],
        capabilities: [
          'Catálogo de pruebas de laboratorio y parámetros por examen',
          'Solicitudes de laboratorio vinculadas a la atención clínica',
          'Registro de resultados integrado al historial de la mascota',
          'Facturación directa de los análisis en el punto de venta',
        ],
      },
      {
        id: 'hospitalizacion-quirofano',
        title: 'Hospitalización y quirófano',
        summary: 'Control de jaulas, internamientos, signos vitales, tratamientos y cirugía.',
        icon: Hospital,
        addonCode: 'hospitalization',
        paragraphs: [
          'Lleva el control de pacientes internados por sede y jaula, con evolución clínica por turno, agenda de tratamientos y reportes quirúrgicos detallados.',
        ],
        capabilities: [
          'Gestión de jaulas por sucursal y tamaño',
          'Hospitalizaciones con notas de evolución y signos vitales',
          'Programación y control de tratamientos durante el internamiento',
          'Quirófano con órdenes quirúrgicas, anestesia, materiales y reporte postoperatorio',
        ],
      },
    ],
  },
  {
    id: 'servicios-especiales',
    title: 'Peluquería y trabajo de campo',
    description: 'Módulos especializados para clínicas que ofrecen estética animal o atención en granjas.',
    features: [
      {
        id: 'peluqueria',
        title: 'Peluquería y estética',
        summary: 'Sesiones de baño y corte con registro de materiales y cobro en caja.',
        icon: Scissors,
        addonCode: 'grooming',
        paragraphs: [
          'Lleva un control ordenado de cada sesión de peluquería canina y felina, los insumos utilizados y el pase directo a cobro en el punto de venta.',
        ],
        capabilities: [
          'Gestión de sesiones de peluquería con estados y responsable',
          'Registro de materiales y productos consumidos en cada sesión',
          'Rol dedicado para peluqueros con vista enfocada en su agenda',
          'Integración directa con ventas pendientes y caja',
        ],
      },
      {
        id: 'veterinaria-campo',
        title: 'Veterinaria de campo',
        summary: 'Zonas geográficas, granjas, vehículos, stock móvil, visitas y rutas.',
        icon: MapPin,
        addonCode: 'fieldwork',
        paragraphs: [
          'Pensado para veterinarios que atienden en campo y ganadería: organiza zonas geográficas, granjas, vehículos con stock móvil, calendario de visitas y centro de control.',
        ],
        capabilities: [
          'Zonas geográficas (región, provincia, distrito, sector) y directorio de granjas',
          'Gestión de vehículos, responsables y reposición de insumos móviles',
          'Calendario de campo, visitas a granjas y tareas operativas',
          'Centro de control para seguir rutas y estado del equipo en campo',
        ],
      },
    ],
  },
  {
    id: 'operacion-comercial',
    title: 'Ventas, inventario y finanzas',
    description: 'Control comercial y administrativo conectado a lo que ocurre en la clínica.',
    features: [
      {
        id: 'ventas-caja',
        title: 'Punto de venta y caja',
        summary: 'Cobro de productos y servicios clínicos, ventas pendientes y cierres de caja.',
        icon: ShoppingCart,
        paragraphs: [
          'Cobra productos de pet shop, medicamentos y atenciones médicas desde un punto de venta ágil, con control de caja por turno e historial de cierres.',
        ],
        capabilities: [
          'Nueva venta con múltiples formas de pago y servicios pendientes por cobrar',
          'Historial de ventas con detalle completo y anulación controlada por rol',
          'Apertura de caja, registro de ingresos/egresos y corte actual',
          'Historial de cierres de caja por turno y sucursal',
        ],
      },
      {
        id: 'inventario-compras',
        title: 'Inventario, compras y kardex',
        summary: 'Productos por sucursal, lotes, compras a proveedores y kardex valorizado.',
        icon: Boxes,
        paragraphs: [
          'Controla el stock de medicamentos, vacunas y accesorios en cada sede, con modalidades de venta, lotes, compras a proveedores y trazabilidad de cada movimiento.',
        ],
        capabilities: [
          'Catálogo de productos con categorías, presentaciones y modos de venta',
          'Registro de compras vinculadas a proveedores y cuentas por pagar',
          'Movimientos de entrada, salida y traslados entre sucursales',
          'Kardex detallado para auditar cada variación de stock',
        ],
      },
      {
        id: 'finanzas',
        title: 'Finanzas y tesorería',
        summary: 'Cuentas de tesorería, movimientos y control de cuentas por pagar.',
        icon: PiggyBank,
        paragraphs: [
          'Supervisa el dinero de tu veterinaria en cuentas de caja, bancos o billeteras digitales, junto a los saldos pendientes con tus proveedores.',
        ],
        capabilities: [
          'Cuentas de tesorería con saldo y movimientos registrados',
          'Transferencias y movimientos desde cierres de caja',
          'Cuentas por pagar a proveedores con registro de abonos parciales o totales',
          'Acceso restringido por rol para administración y gerencia',
        ],
      },
      {
        id: 'reportes-avanzados',
        title: 'Reportes avanzados',
        summary: 'Indicadores consolidados de ventas, clínica, inventario, caja, finanzas y campo.',
        icon: BarChart3,
        addonCode: 'advanced_reports',
        paragraphs: [
          'Analiza el desempeño de tu clínica sin armar hojas de cálculo manuales: consulta métricas filtradas por fechas y sucursal desde un panel consolidado.',
        ],
        capabilities: [
          'Resumen de ventas, ticket promedio y servicios más solicitados',
          'Indicadores de atenciones clínicas, inventario y cierres de caja',
          'Consolidado financiero y de operación de campo',
          'Filtros por rango de fechas y sucursal',
        ],
      },
    ],
  },
  {
    id: 'portal-organizacion',
    title: 'Portal del cliente y multi-sucursal',
    description: 'Experiencia digital para los dueños de mascotas y control para crecer con varias sedes.',
    features: [
      {
        id: 'portal-cliente',
        title: 'Portal del cliente (historial clínico)',
        summary: 'Cada clínica tiene su propia dirección pública para que sus clientes consulten el historial.',
        icon: FileHeart,
        paragraphs: [
          'Tus clientes ingresan a la dirección de tu clínica (vet-app.gaedet.com/tu-clinica), consultan sus sedes y revisan el historial clínico de sus mascotas con su documento de identidad, sin instalar nada.',
        ],
        capabilities: [
          'Dirección propia por clínica sin configurar dominios ni servidores',
          'Consulta de mascotas e historial clínico con documento de identidad',
          'Directorio público de sedes y ubicaciones de tu clínica',
          'Protección contra consultas abusivas con límites de intentos',
        ],
      },
      {
        id: 'citas-en-linea',
        title: 'Solicitud de citas en línea',
        summary: 'Tus clientes solicitan citas desde el portal público eligiendo mascota, sede y horario.',
        icon: Globe,
        addonCode: 'online_booking',
        paragraphs: [
          'Habilita la recepción de solicitudes de cita desde el portal de tu clínica. Las solicitudes llegan directo a la agenda de recepción para ser confirmadas por tu equipo.',
        ],
        capabilities: [
          'Solicitud de cita por internet vinculada al cliente y su mascota',
          'Selección de sucursal, tipo de atención y fecha preferida',
          'Entrada directa a la agenda de la clínica con estado «Solicitada»',
          'Límites de seguridad por IP y documento para evitar spam',
        ],
      },
      {
        id: 'multi-sucursal-roles',
        title: 'Multi-sucursal, personal y seguridad',
        summary: 'Operación aislada por clínica, control por sucursal y 9 roles especializados.',
        icon: Building2,
        paragraphs: [
          'El plan base incluye 1 sucursal y 3 usuarios. Cuando tu clínica crece, agregas usuarios o sedes adicionales sin cambiar de sistema ni migrar tus datos.',
        ],
        capabilities: [
          'Aislamiento completo de datos por clínica (un espacio independiente por empresa)',
          'Roles específicos: administrador, gerente, veterinario, asistente, recepcionista, cajero, almacenero, peluquero y supervisor',
          'Personal asignable a una o varias sucursales',
          'Preferencias de apariencia (modo claro/oscuro, tamaño de letra y densidad) y catálogos editables',
        ],
        note: 'El plan base incluye 3 usuarios activos y 1 sucursal. Puedes sumar bloques de usuarios o sucursales extra cuando lo necesites.',
      },
    ],
  },
]

export const QUICK_OVERVIEW_MODULES: { icon: LucideIcon; title: string; desc: string; isAddon?: boolean }[] = [
  { icon: CalendarDays, title: 'Agenda y recepción', desc: 'Calendario, cola de atención y recordatorios.' },
  { icon: Stethoscope, title: 'Historia y consultorio', desc: 'Expediente digital, recetas y planes de salud.' },
  { icon: ShoppingCart, title: 'Ventas y caja', desc: 'POS integrado a clínica y cierres por turno.' },
  { icon: Boxes, title: 'Inventario y kardex', desc: 'Stock por sede, lotes, compras y proveedores.' },
  { icon: Wallet, title: 'Finanzas', desc: 'Tesorería y cuentas por pagar a proveedores.' },
  { icon: FileHeart, title: 'Portal del cliente', desc: 'Consulta de historial clínico y sedes en línea.' },
  { icon: Hospital, title: 'Hospitalización y quirófano', desc: 'Jaulas, evolución, signos vitales y cirugía.', isAddon: true },
  { icon: FlaskConical, title: 'Laboratorio', desc: 'Catálogo de pruebas, solicitudes y resultados.', isAddon: true },
  { icon: Scissors, title: 'Peluquería', desc: 'Sesiones de estética, insumos y facturación.', isAddon: true },
  { icon: MapPin, title: 'Veterinaria de campo', desc: 'Granjas, zonas, vehículos, stock móvil y rutas.', isAddon: true },
  { icon: BarChart3, title: 'Reportes avanzados', desc: 'Panel analítico consolidado por módulo y sede.', isAddon: true },
  { icon: Globe, title: 'Citas en línea', desc: 'Reservas desde el portal público de tu clínica.', isAddon: true },
]
