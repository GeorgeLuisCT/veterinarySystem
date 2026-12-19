import {
  BookHeart,
  Building2,
  Car,
  Cog,
  Fence,
  ListTree,
  HeartPulse,
  MapPinned,
  History,
  KeyRound,
  ShieldCheck,
  SlidersHorizontal,
  Stethoscope,
  Store,
  Tags,
  Truck,
  UserCog,
  Warehouse,
  type LucideIcon,
} from "lucide-react";
import { hasAny, PERM } from "@/config/permissions";

/**
 * SECCIÓN CONFIGURACIÓN: catálogos y ajustes de la empresa, agrupados por tema (como en el hotel).
 * La página /dashboard/settings, el breadcrumb y la visibilidad por permiso salen de aquí. Para agregar una opción: una línea en su grupo.
 */
export interface SettingsItem {
  href: string;
  icon: LucideIcon;
  label: string;
  description: string;
  /** Basta con tener uno de estos permisos para verla; vacío = todos. */
  permissions: string[];
  /** Palabras extra para el buscador. */
  keywords?: string;
  /** Aún no existe: se muestra atenuada con «Próximamente», sin enlace. */
  soon?: boolean;
}

export interface SettingsGroup {
  title: string;
  subtitle: string;
  icon: LucideIcon;
  /** Clases del cuadro del ícono de las tarjetas del grupo. */
  tile: string;
  items: SettingsItem[];
}

export const SETTINGS_URL = "/dashboard/settings";


export const SETTINGS_GROUPS: SettingsGroup[] = [
  {
    title: "Empresa",
    subtitle: "Quién es tu veterinaria y quién la usa",
    icon: Building2,
    tile: "bg-purple-500/10 text-purple-600 dark:text-purple-400",
    items: [
      { href: `${SETTINGS_URL}/users`, icon: ShieldCheck, label: "Usuarios", description: "Quién entra al sistema, con qué roles y en qué sucursales.", permissions: [PERM.usersManage], keywords: "cuentas accesos roles contraseña seguridad" },
      { href: `${SETTINGS_URL}/roles`, icon: KeyRound, label: "Roles y permisos", description: "Qué puede hacer cada rol: crea roles propios y marca sus permisos.", permissions: [PERM.rolesManage], keywords: "roles permisos accesos seguridad perfiles" },
      { href: `${SETTINGS_URL}/audit`, icon: History, label: "Registro de actividad", description: "Quién hizo qué y cuándo: ventas, caja, accesos, usuarios y clientes.", permissions: [PERM.auditView], keywords: "auditoría historial trazabilidad bitácora registro accesos" },
      { href: `${SETTINGS_URL}/staff`, icon: UserCog, label: "Personal", description: "Directorio de empleados: cargo, contacto y sucursales.", permissions: [PERM.employeesManage], keywords: "empleados trabajadores veterinarios" },
      { href: `${SETTINGS_URL}/branches`, icon: Store, label: "Sucursales", description: "Nombre, dirección y zona horaria de cada sede.", permissions: [PERM.branchesManage], keywords: "sede dirección zona horaria hora" },
      { href: `${SETTINGS_URL}/company`, icon: Building2, label: "Datos de la empresa", description: "Nombre comercial y rubro que se muestran en el portal.", permissions: [PERM.settingsCompany], keywords: "razón social ruc nombre", soon: true },
    ],
  },
  {
    title: "Clínica",
    subtitle: "Lo que ofreces y con qué atiendes",
    icon: Stethoscope,
    tile: "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400",
    items: [
      { href: `${SETTINGS_URL}/clinical-catalog`, icon: BookHeart, label: "Catálogo clínico", description: "Servicios y procedimientos, pruebas de laboratorio y plantillas de receta.", permissions: [PERM.clinicalCatalogs], keywords: "servicios precios exámenes laboratorio recetas plantillas" },
      { href: `${SETTINGS_URL}/health-plans`, icon: HeartPulse, label: "Planes de salud", description: "Paquetes de servicios con precio que ofreces a tus clientes.", permissions: [PERM.clinicalCatalogs], keywords: "paquetes vacunación desparasitación preventivo" },
      { href: `${SETTINGS_URL}/cages`, icon: Fence, label: "Jaulas", description: "Las jaulas de hospitalización de cada sucursal y su tamaño.", permissions: [PERM.hospitalizationManage], keywords: "hospitalización internamiento" },
    ],
  },
  {
    title: "Inventario",
    subtitle: "Cómo se ordenan tus productos y a quién compras",
    icon: Warehouse,
    tile: "bg-blue-500/10 text-blue-600 dark:text-blue-400",
    items: [
      { href: `${SETTINGS_URL}/product-categories`, icon: Tags, label: "Categorías de productos", description: "Las categorías con las que se agrupan y filtran los productos.", permissions: [PERM.inventoryManage], keywords: "productos clasificación" },
      { href: `${SETTINGS_URL}/suppliers`, icon: Truck, label: "Proveedores", description: "A quién le compras: datos de contacto y documento.", permissions: [PERM.inventoryManage], keywords: "compras distribuidores" },
    ],
  },
  {
    title: "Veterinaria de campo",
    subtitle: "Dónde trabajas y con qué te movilizas",
    icon: MapPinned,
    tile: "bg-amber-500/10 text-amber-600 dark:text-amber-400",
    items: [
      { href: `${SETTINGS_URL}/geo-zones`, icon: MapPinned, label: "Zonas geográficas", description: "Regiones, provincias, distritos y sectores donde están las granjas.", permissions: [PERM.fieldworkManage], keywords: "región provincia distrito sector" },
      { href: `${SETTINGS_URL}/vehicles`, icon: Car, label: "Vehículos", description: "Las unidades móviles, su placa, responsable y sucursal.", permissions: [PERM.fieldworkManage], keywords: "camioneta movilidad placa" },
    ],
  },
  {
    title: "Sistema",
    subtitle: "Cómo se ve y se comporta la aplicación",
    icon: Cog,
    tile: "bg-slate-500/10 text-slate-600 dark:text-slate-300",
    items: [
      { href: `${SETTINGS_URL}/catalogs`, icon: ListTree, label: "Catálogos", description: "Listas que se ofrecen al registrar: especies, vías de administración, presentaciones, unidades…", permissions: [PERM.settingsCatalogs], keywords: "listas opciones especies vías presentaciones unidades tipos valores enums" },
      { href: `${SETTINGS_URL}/preferences`, icon: SlidersHorizontal, label: "Preferencias", description: "Letra, pantalla de inicio, duración de citas, menú y cierre por inactividad.", permissions: [], keywords: "preferencias ajustes tema letra inicio menú inactividad personalizar" },
    ],
  },
];

export const canSee = (item: Pick<SettingsItem, "permissions">, granted: readonly string[] | undefined) =>
  hasAny(granted, item.permissions);
