import {
  ShoppingCart,
  Boxes,
  Users,
  Stethoscope,
  CalendarDays,
  MapPin,
  PiggyBank,
  Settings,
  BarChart3,
  Wallet,
  Hospital,
  Scissors,
} from "lucide-react";
import { need, PERM } from "@/config/permissions";
import { SETTINGS_GROUPS, SETTINGS_URL } from "@/config/settings";

export const navigationConfig = {
  // La información de usuario y equipos se mantiene igual
  user: {
    name: "shadcn",
    email: "m@example.com",
    avatar: "/avatars/shadcn.jpg",
  },
  teams: [
    { name: "ViocampoVet", logo: ShoppingCart, plan: "Enterprise" },
    { name: "Acme Corp.", logo: Boxes, plan: "Startup" },
    { name: "Evil Corp.", logo: Users, plan: "Free" },
  ],

  // --- ESTRUCTURA DE NAVEGACIÓN REORGANIZADA ---
  navMain: [
    // --- MÓDULO 1: RECEPCIÓN Y AGENDA ---
    {
      title: "Agenda",
      key: "schedule",
      url: "/dashboard/schedule",
      icon: CalendarDays,
      permissions: need(PERM.appointmentsView),
      items: [
        { title: "Calendario", url: "/dashboard/schedule/calendar", permissions: need(PERM.appointmentsView) },
        { title: "Recepción", url: "/dashboard/schedule/attentions", permissions: need(PERM.appointmentsView) },
        { title: "Recordatorios", url: "/dashboard/schedule/reminders", permissions: need(PERM.remindersManage) },
      ],
    },
    {
      title: "Clientes y Pacientes",
      key: "crm",
      url: "/dashboard/crm",
      icon: Users,
      permissions: need(PERM.customersView),
      items: [
        { title: "Gestionar Clientes", url: "/dashboard/crm/customers", permissions: need(PERM.customersView) },
        { title: "Gestionar Pacientes", url: "/dashboard/crm/patients", permissions: need(PERM.customersView) },
      ],
    },

    // --- MÓDULO 2: CLÍNICO ---
    {
      title: "Módulo Clínico",
      key: "clinical",
      url: "/dashboard/clinical",
      icon: Stethoscope,
      permissions: need(PERM.clinicalAttend, PERM.clinicalHistory, PERM.hospitalizationManage, PERM.laboratoryManage, PERM.surgeryManage),
      items: [
        { title: "Historial Clínico", url: "/dashboard/clinical/medical-history", permissions: need(PERM.clinicalHistory) },
        { title: "Consultorio", url: "/dashboard/clinical/consultory", permissions: need(PERM.clinicalAttend) },
        { title: "Hospitalización", url: "/dashboard/clinical/hospitalization", icon: Hospital, permissions: need(PERM.hospitalizationManage) },
        { title: "Laboratorio", url: "/dashboard/clinical/laboratory", icon: Hospital, permissions: need(PERM.laboratoryManage) },
        { title: "Quirófano", url: "/dashboard/clinical/operating-room", icon: Hospital, permissions: need(PERM.surgeryManage) },
      ],
    },

    // --- MÓDULO 3: OPERACIONES Y VENTAS ---
    {
      title: "Punto de Venta",
      key: "pos",
      url: "/dashboard/pos",
      icon: ShoppingCart,
      permissions: need(PERM.salesManage, PERM.salesView),
      items: [
        { title: "Nueva Venta", url: "/dashboard/pos/sales/new", permissions: need(PERM.salesManage) },
        { title: "Historial De Ventas", url: "/dashboard/pos/sales/history", permissions: need(PERM.salesView) },
      ],
    },
    {
      title: "Caja",
      key: "cashbox",
      url: "/dashboard/cashbox",
      icon: Wallet,
      permissions: need(PERM.cashView, PERM.cashHistory),
      items: [
        { title: "Corte Actual", url: "/dashboard/cashbox/current", permissions: need(PERM.cashView) },
        { title: "Historial De Cierres", url: "/dashboard/cashbox/history", permissions: need(PERM.cashHistory) },
      ],
    },
    {
      title: "Inventario",
      key: "inventory",
      url: "/dashboard/inventory",
      icon: Boxes,
      permissions: need(PERM.inventoryView),
      items: [
        { title: "Productos", url: "/dashboard/inventory/products", permissions: need(PERM.inventoryView) },
        { title: "Compras", url: "/dashboard/inventory/movements/purchase", permissions: need(PERM.inventoryManage) },
        { title: "Movimientos", url: "/dashboard/inventory/movements", permissions: need(PERM.inventoryView) },
      ],
    },

    // --- MÓDULO 4: VETERINARIA DE CAMPO ---
    {
      title: "Veterinaria de Campo",
      key: "fieldwork",
      url: "/dashboard/fieldwork",
      icon: MapPin,
      permissions: need(PERM.fieldworkManage),
      items: [
        { title: "Calendario", url: "/dashboard/fieldwork/calendar", permissions: need(PERM.fieldworkManage) },
        { title: "Visitas a Granjas", url: "/dashboard/fieldwork/visits", permissions: need(PERM.fieldworkManage) },
        { title: "Gestión de Insumos", url: "/dashboard/fieldwork/supplies", permissions: need(PERM.fieldworkManage) },
        { title: "Centro de Control", url: "/dashboard/fieldwork/control-center", permissions: need(PERM.fieldworkManage) },
        { title: "Granjas", url: "/dashboard/fieldwork/farms", permissions: need(PERM.fieldworkManage) },
      ],
    },
    {
      title: "Peluquería",
      key: "grooming",
      url: "/dashboard/grooming",
      icon: Scissors,
      permissions: need(PERM.groomingManage),
      items: []
    }
  ],

  // --- SECCIÓN DE ADMINISTRACIÓN (ANTES "PROJECTS") ---
  projects: [
    {
      title: "Reportes",
      key: "reports",
      url: "/dashboard/reports",
      icon: BarChart3,
      permissions: need(PERM.reportsView),
      items: [],
    },
    {
      title: "Finanzas",
      key: "finance",
      url: "/dashboard/finance",
      icon: PiggyBank,
      permissions: need(PERM.treasuryView, PERM.financeManage),
      items: [
        { title: "Tesorería", url: "/dashboard/finance/finance", permissions: need(PERM.treasuryView, PERM.financeManage) },
        { title: "Cuentas por Pagar", url: "/dashboard/finance/payable", permissions: need(PERM.financeManage) },
      ],
    },
    // Catálogos y ajustes: cada tarjeta de la página filtra por permiso; «Preferencias» la ve todo el mundo.
    {
      key: "settings",
      title: "Configuración",
      url: "/dashboard/settings",
      icon: Settings,
      permissions: need(),
      items: [],
    },
  ],
};

// El breadcrumbMap se actualiza automáticamente con la nueva estructura
export const breadcrumbMap: Record<string, { title: string; subtitle?: string }> =
  [...navigationConfig.navMain, ...navigationConfig.projects].reduce((acc, section) => {
    if (section.url) acc[section.url] = { title: section.title };
    section.items?.forEach(item => {
      if (item.url) acc[item.url] = { title: section.title, subtitle: item.title };
    });
    return acc;
  }, {} as Record<string, { title: string; subtitle?: string }>);

// Las pantallas de Configuración no van en el menú (se entra por su página), pero sí en el breadcrumb.
SETTINGS_GROUPS.flatMap((g) => g.items).forEach((item) => {
  breadcrumbMap[item.href] = { title: "Configuración", subtitle: item.label };
});
breadcrumbMap[SETTINGS_URL] = { title: "Configuración" };
