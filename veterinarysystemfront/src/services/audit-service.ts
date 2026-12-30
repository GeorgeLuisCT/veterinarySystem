import api from "@/services/api";
import type { PaginatedResponse } from "@/types/paginated-response";

/** Una fila del registro de actividad (`/api/audit-logs`). `occurredAt` viene en UTC con zona (ISO 8601). */
export interface AuditLogEntry {
  id: string;
  occurredAt: string;
  event: string;
  eventLabel: string;
  category: string;
  entityType: string;
  entityId: string | null;
  summary: string;
  branchId: string | null;
  actorUserId: string | null;
  actorEmail: string | null;
  impersonatedBy: string | null;
  ip: string | null;
  before: unknown;
  after: unknown;
}

export interface AuditEventInfo {
  code: string;
  category: string;
  label: string;
}

export interface AuditCatalog {
  events: AuditEventInfo[];
  categories: Record<string, string>;
}

export interface AuditFilters {
  from?: string;
  to?: string;
  category?: string;
  event?: string;
  q?: string;
  page: number;
  size: number;
}

export const AuditService = {
  catalog: async (): Promise<AuditCatalog> => (await api.get<AuditCatalog>("/audit-logs/catalog")).data,
  list: async (filters: AuditFilters): Promise<PaginatedResponse<AuditLogEntry>> => {
    const params = Object.fromEntries(Object.entries(filters).filter(([, v]) => v !== undefined && v !== ""));
    return (await api.get<PaginatedResponse<AuditLogEntry>>("/audit-logs", { params })).data;
  },
};

export default AuditService;
