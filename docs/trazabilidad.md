# Trazabilidad: registro de actividad

ADR 0003 §7. Un solo registro por clínica, solo de anexado, escrito en la misma transacción que el cambio.

## Tabla

`audit_logs` en cada schema de clínica (`Modules/Audit/AuditLog.cs`): `id` (UUID v7), `occurred_at` (`timestamptz`, UTC), `event`,
`category`, `entity_type`, `entity_id`, `summary`, `branch_id`, `actor_user_id`, `actor_email`, `impersonated_by`, `ip`,
`before`/`after` (`jsonb`).

**Solo de anexado**: un trigger (`audit_logs_append_only`) rechaza `UPDATE`, `DELETE` y `TRUNCATE` con el error
`audit_logs es solo de anexado: … no está permitido` (SQLSTATE 42501), incluso con acceso directo a la base. La auditoría de la
plataforma (`platform.platform_audit_logs`) tiene el mismo trigger.

## Catálogo único de eventos

`Modules/Audit/AuditEvents.cs`. Cada evento tiene código, categoría (`money`, `access`, `customers`, `settings`) y etiqueta. `Stage`
rechaza un código que no esté en el catálogo.

| Categoría | Eventos |
|---|---|
| Dinero | ventas (creada, modificada, finalizada, anulada), cobros (agregado, modificado, eliminado), caja (apertura, movimiento, cierre), tesorería (cuenta creada/modificada/eliminada, movimiento), egresos, transferencias, cuentas por pagar (registro y pago) |
| Accesos | login correcto y fallido, logout, sucursal elegida, cambio y recuperación de contraseña, usuarios (alta, correo de acceso, habilitar/deshabilitar, eliminar, cambio de roles), roles (crear, modificar, eliminar), sesión de soporte iniciada |
| Clientes y pacientes | alta, modificación (antes → después), desactivación, restauración y eliminación de clientes y de pacientes |
| Configuración | sucursal modificada (incluida la zona horaria) |

## Cómo se registra

```csharp
// En el servicio, antes del SaveChanges del cambio (misma transacción):
_audit.Stage(AuditEvents.CustomerUpdated, "customer", customer.Id.ToString(),
    $"Modificó al cliente {customer.Name}", before, after);
await _db.SaveChangesAsync(ct);

// Sin otro cambio que guardar (login fallido, logout): Stage + SaveChanges.
await _audit.WriteAsync(AuditEvents.LoginFailed, "user", null, "...", ct: ct);
```

- Autor (`actor_user_id`, `actor_email`), sucursal, IP y `impersonated_by` (correo del soporte cuando la sesión es una suplantación)
  salen de la sesión; se pueden indicar con `AuditActor`/`branchId` cuando no hay sesión (login).
- Si el id lo genera la base (alta), se guarda dentro de `InTransactionAsync`: `SaveChanges` → `Stage` con el id → `SaveChanges`.
- `ReloadAsync`/limpiezas del `ChangeTracker` descartan lo pendiente: escribir el evento antes (ver `SaleService.AuditAsync`).

**Regla**: toda operación nueva que mueva dinero, cambie accesos (usuarios, roles, permisos, contraseñas, correo de acceso) o datos de
clientes/pacientes registra su evento. Si no existe, se agrega al catálogo.

## Consulta

- `GET /api/audit-logs?from&to&category&event&userId&entityType&entityId&branchId&q&page&size` (permiso `audit.view`). Las fechas
  `from`/`to` son días de la sucursal (se convierten a UTC con su zona); orden del más reciente al más antiguo; `size` ≤ 200.
- `GET /api/audit-logs/catalog`: eventos y categorías.
- Pantalla: **Configuración → Registro de actividad** (`/<clínica>/dashboard/settings/audit`): filtros, búsqueda, detalle con antes/después;
  las horas se muestran en la zona de la sucursal elegida.

## Pendiente

- Exportar el registro y política de retención (hoy no se purga nada; una purga necesitaría desactivar el trigger a propósito).
- Eventos de inventario (ajustes, compras) y clínicos (historia, recetas) no están en el catálogo todavía.
