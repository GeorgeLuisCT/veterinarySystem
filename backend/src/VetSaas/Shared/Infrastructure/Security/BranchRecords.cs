using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.EntityFrameworkCore;
using VetSaas.Shared.Infrastructure.Persistence;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>
/// Tipo de registro que pertenece a una sucursal: cómo leer su(s) sucursal(es) a partir del id y qué decir cuando queda fuera del
/// alcance (el mismo 404 que si no existiera). Varias filas = el registro es visible si alguna es del usuario (producto o empleado
/// con varias sedes, traslado con origen y destino); ninguna fila o solo nulos = de toda la clínica.
/// </summary>
public sealed record BranchRecordKind(string Name, string NotFoundMessage, Func<TenantDbContext, Guid, IQueryable<Guid?>> Branches);

/// <summary>
/// MAPA ÚNICO de registros por sucursal (ver <c>docs/autorizacion.md</c> → «Alcance por sucursal» → «Registros por id»):
/// <list type="bullet">
/// <item><see cref="Routes"/>: rutas con un id en la ruta (<c>{id:guid}</c>, <c>{attentionId:guid}</c>…) o en la query (<c>?id=</c>).</item>
/// <item><see cref="References"/>: propiedades del cuerpo que apuntan a un registro de una sucursal (jaula, laboratorio, quirófano…).</item>
/// <item><see cref="ClinicWideRoutes"/> y <see cref="ClinicWideReferences"/>: lo que es de toda la clínica, con el motivo.</item>
/// </list>
/// <see cref="BranchRecordFilter"/> lo aplica a cada endpoint y <see cref="BranchRecordGuard"/> impide arrancar si un id queda sin
/// clasificar.
/// </summary>
public static class BranchRecords
{
    public static readonly BranchRecordKind Sale = new("venta", "Venta no encontrada",
        (db, id) => db.Sales.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.BranchId));

    public static readonly BranchRecordKind CashSession = new("caja", "Sesión de caja no encontrada",
        (db, id) => db.CashSessions.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.BranchId));

    public static readonly BranchRecordKind Cage = new("jaula", "Jaula no encontrada",
        (db, id) => db.Cages.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.BranchId));

    public static readonly BranchRecordKind Hospitalization = new("hospitalización", "Hospitalización no encontrada",
        (db, id) => db.Hospitalizations.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.Cage.BranchId));

    public static readonly BranchRecordKind Appointment = new("cita", "Cita no encontrada",
        (db, id) => db.Appointments.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.BranchId));

    public static readonly BranchRecordKind Attention = new("atención", "Atención no encontrada",
        (db, id) => db.Attentions.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.BranchId));

    public static readonly BranchRecordKind ClinicalAttention = new("atención clínica", "Atención clínica no encontrada",
        (db, id) => db.ClinicalAttentions.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.Attention.BranchId));

    public static readonly BranchRecordKind LaboratoryRequest = new("solicitud de laboratorio", "Solicitud de laboratorio no encontrada",
        (db, id) => db.LaboratoryRequests.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.Laboratory.BranchId));

    public static readonly BranchRecordKind LaboratoryRequestItem = new("examen solicitado", "Examen solicitado no encontrado",
        (db, id) => db.LaboratoryRequestItems.IgnoreQueryFilters().Where(x => x.Id == id)
            .Select(x => (Guid?)x.LaboratoryRequest.Laboratory.BranchId));

    public static readonly BranchRecordKind GroomingSession = new("sesión de peluquería", "Sesión de peluquería no encontrada",
        (db, id) => db.GroomingSessions.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.Attention.BranchId));

    /// <summary>Orden quirúrgica: la sede de su quirófano; sin quirófano, la de la atención que la originó; sin ninguna, de la clínica.</summary>
    public static readonly BranchRecordKind SurgicalOrder = new("orden quirúrgica", "Orden quirúrgica no encontrada",
        (db, id) => db.SurgicalOrders.IgnoreQueryFilters().Where(x => x.Id == id).Select(x =>
            x.OperatingRoom != null ? (Guid?)x.OperatingRoom.BranchId
            : x.ClinicalAttention != null ? (Guid?)x.ClinicalAttention.Attention.BranchId
            : null));

    public static readonly BranchRecordKind SurgicalReport = new("informe quirúrgico", "Informe quirúrgico no encontrado",
        (db, id) => db.SurgicalReports.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.Attention.BranchId));

    /// <summary>Movimiento de inventario: visible desde el origen o desde el destino (traslados).</summary>
    public static readonly BranchRecordKind InventoryMovement = new("movimiento de inventario", "Movimiento no encontrado",
        (db, id) => db.InventoryMovements.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.SourceBranchId)
            .Concat(db.InventoryMovements.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => x.TargetBranchId)));

    /// <summary>Empleado: visible si está activo en alguna sucursal del usuario (dado de baja en todas: cuentan todos sus vínculos).</summary>
    public static readonly BranchRecordKind Employee = new("empleado", "Empleado no encontrado",
        (db, id) => db.EmployeeBranches.IgnoreQueryFilters()
            .Where(x => x.EmployeeId == id && (x.Active || !db.EmployeeBranches.Any(o => o.EmployeeId == id && o.Active)))
            .Select(x => (Guid?)x.BranchId));

    /// <summary>Usuario: las sucursales de su empleado (con la misma regla que el empleado).</summary>
    public static readonly BranchRecordKind User = new("usuario", "Usuario no encontrado",
        (db, id) => db.Users.IgnoreQueryFilters().Where(x => x.Id == id)
            .SelectMany(x => x.Employee.EmployeeBranches)
            .Where(x => x.Active || !db.EmployeeBranches.Any(o => o.EmployeeId == x.EmployeeId && o.Active))
            .Select(x => (Guid?)x.BranchId));

    public static readonly BranchRecordKind Laboratory = new("laboratorio", "Laboratorio no encontrado",
        (db, id) => db.Laboratories.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.BranchId));

    public static readonly BranchRecordKind OperatingRoom = new("quirófano", "Sala de operaciones no encontrada",
        (db, id) => db.OperatingRooms.IgnoreQueryFilters().Where(x => x.Id == id).Select(x => (Guid?)x.BranchId));

    /// <summary>Rutas con id: prefijo del patrón → parámetro (de ruta o de query) → tipo de registro. Gana el prefijo más largo.</summary>
    public static readonly IReadOnlyList<(string Prefix, string Param, BranchRecordKind Kind)> Routes =
    [
        ("/api/sales/{id:guid}", "id", Sale),
        ("/api/cash-sessions/{id:guid}", "id", CashSession),
        ("/api/cages/{id:guid}", "id", Cage),
        ("/api/hospitalizations/{id:guid}", "id", Hospitalization),
        ("/api/hospitalizations/{hospitalizationId:guid}", "hospitalizationId", Hospitalization),
        ("/api/appointments/{id:guid}", "id", Appointment),
        ("/api/attentions/{id:guid}", "id", Attention),
        ("/api/clinical-attentions/{id:guid}", "id", ClinicalAttention),
        ("/api/clinical-attentions/by-attention/{attentionId:guid}", "attentionId", Attention),
        ("/api/laboratory-requests/{id:guid}", "id", LaboratoryRequest),
        ("/api/laboratory-requests/items/{requestItemId:guid}", "requestItemId", LaboratoryRequestItem),
        ("/api/grooming-sessions/{id:guid}", "id", GroomingSession),
        ("/api/grooming-sessions/by-attention/{attentionId:guid}", "attentionId", Attention),
        ("/api/surgical-orders/{id:guid}", "id", SurgicalOrder),
        ("/api/surgical-reports/{id:guid}", "id", SurgicalReport),
        ("/api/surgical-reports/by-attention/{attentionId:guid}", "attentionId", Attention),
        ("/api/inventory-movements/{id:guid}", "id", InventoryMovement),
        ("/api/employees/", "id", Employee),
        ("/api/user/{userId:guid}", "userId", User),
    ];

    /// <summary>Rutas con id que no son de una sucursal (prefijo → motivo).</summary>
    public static readonly IReadOnlyDictionary<string, string> ClinicWideRoutes = new Dictionary<string, string>
    {
        ["/api/branches/{id:guid}"] = "la ruta es la sucursal misma: IBranchScope.EnsureAsync (403)",
        ["/api/branches/{branchId:guid}"] = "la ruta es la sucursal misma: IBranchScope.RequireAsync (403)",
        ["/api/accounts-payable/"] = "cuentas por pagar a proveedores: de toda la clínica",
        ["/api/treasury-accounts/"] = "cuentas de tesorería: de toda la clínica",
        ["/api/catalogs/"] = "catálogos configurables: de toda la clínica",
        ["/api/roles/"] = "roles: de toda la clínica",
        ["/api/reminders/"] = "recordatorios del paciente: la historia del paciente es de toda la clínica",
        ["/api/surgical-orders/pending/by-animal/"] = "órdenes pendientes del paciente: la historia del paciente es de toda la clínica",
        ["/api/laboratory-tests/"] = "catálogo de exámenes (su activación por laboratorio no cambia de sede)",
        ["/api/products/"] = "catálogo de productos: se vincula a todas las sedes (activo o no en cada una); el detalle muestra solo las existencias de las sedes del usuario y la activación por sede pasa por IBranchScope",
        ["/api/employees/soft-delete"] = "acción por sede (desactivar en una sucursal): la sucursal pasa por IBranchScope (403)",
        ["/api/employees/restore"] = "acción por sede (activar en una sucursal): la sucursal pasa por IBranchScope (403)",
        ["/api/customers/"] = "clientes: de toda la clínica",
        ["/api/animals/"] = "pacientes: de toda la clínica",
        ["/api/suppliers/"] = "proveedores: de toda la clínica",
        ["/api/clinical-services/"] = "catálogo de servicios (la activación por sede pasa por IBranchScope)",
        ["/api/health-plans/"] = "planes de salud: de toda la clínica",
        ["/api/prescription-templates/"] = "plantillas de receta: de toda la clínica",
        ["/api/farms"] = "granjas (trabajo de campo): de toda la clínica",
        ["/api/geo-zones"] = "zonas (trabajo de campo): de toda la clínica",
        ["/api/fieldwork/"] = "trabajo de campo (zonas, granjas, vehículos, visitas, tareas): de toda la clínica; la sede base del vehículo pasa por IBranchScope",
    };

    /// <summary>
    /// Propiedades del cuerpo que apuntan a un registro de una sucursal: «Tipo.Propiedad» (gana) o solo «Propiedad». Fuera de alcance
    /// → el mismo 404 que si no existiera.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, BranchRecordKind> References = new Dictionary<string, BranchRecordKind>
    {
        ["CageId"] = Cage,
        ["LaboratoryId"] = Laboratory,
        ["OperatingRoomId"] = OperatingRoom,
        ["OperationRoomId"] = OperatingRoom,
        ["AttentionId"] = Attention,
        ["SourceAttentionId"] = Attention,
        ["AppointmentId"] = Appointment,
        ["OrderId"] = SurgicalOrder,
        ["SurgicalOrderId"] = SurgicalOrder,
        ["CashSessionId"] = CashSession,
        ["SaleId"] = Sale,
        ["ClinicalAttentionId"] = ClinicalAttention,
        ["HospitalizationId"] = Hospitalization,
        ["EmployeeUpdateRequest.Id"] = Employee,
    };

    /// <summary>
    /// Propiedades «…Id» del cuerpo que no se comprueban aquí (nombre → motivo): apuntan a algo de toda la clínica o su servicio ya
    /// exige que sea de la sucursal de la operación.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> ClinicWideReferences = new Dictionary<string, string>
    {
        ["Id"] = "id propio de un catálogo de toda la clínica (cliente, paciente, proveedor, producto, modo de venta)",
        ["ProductId"] = "catálogo de productos; las existencias se toman de la sucursal de la operación (ya en el alcance)",
        ["BatchId"] = "lote del producto: de toda la clínica (las existencias por sede salen del kárdex de la sucursal de la operación)",
        ["SaleModeId"] = "modo de venta del producto: de toda la clínica",
        ["CategoryId"] = "categoría de producto: de toda la clínica",
        ["ClinicalServiceId"] = "catálogo de servicios clínicos: de toda la clínica",
        ["RecommendedServiceId"] = "catálogo de servicios clínicos: de toda la clínica",
        ["FinalServiceId"] = "catálogo de servicios clínicos: de toda la clínica",
        ["TestId"] = "catálogo de exámenes de laboratorio: de toda la clínica",
        ["ParameterId"] = "parámetro del examen (catálogo); el examen solicitado se comprueba por la ruta",
        ["AnimalId"] = "paciente: la historia del paciente es de toda la clínica",
        ["OwnerId"] = "cliente: de toda la clínica",
        ["CustomerId"] = "cliente: de toda la clínica",
        ["SupplierId"] = "proveedor: de toda la clínica",
        ["DocumentTypeId"] = "tipo de documento: catálogo",
        ["TreasuryAccountId"] = "cuenta de tesorería: de toda la clínica",
        ["PaymentTreasuryAccountId"] = "cuenta de tesorería: de toda la clínica",
        ["SourceAccountId"] = "cuenta de tesorería: de toda la clínica",
        ["TargetAccountId"] = "cuenta de tesorería: de toda la clínica",
        ["ServiceItemId"] = "cargo cobrable: SaleService exige que sea de la sucursal de la venta (ya en el alcance)",
        ["VehicleId"] = "trabajo de campo: de toda la clínica",
        ["ZoneId"] = "trabajo de campo: de toda la clínica",
        ["ParentId"] = "trabajo de campo (zona padre): de toda la clínica",
        ["FarmId"] = "trabajo de campo: de toda la clínica",
        ["FieldVisitId"] = "trabajo de campo: de toda la clínica",
        ["CurrentVisitId"] = "trabajo de campo: de toda la clínica",
        ["EmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["SellerId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["CashierId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AttendingEmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["VeterinarianId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["StylistId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["SurgeonId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AnesthetistId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AnesthesiologistId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AssistantId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AssignedProfessionalId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["RequestingEmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["RequestedById"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["RequestedByEmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["RegisteredById"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["RecordedByEmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["PerformedById"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["CompletedByEmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AuthorId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AdministeredByEmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["FieldVetId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
        ["AssignedVetEmployeeId"] = "personal de la clínica: referencia a una persona, no a datos de otra sede",
    };

    /// <summary>
    /// Regla de una ruta con id: la del prefijo más largo (incluidas las de toda la clínica, que no se comprueban). Un id hijo
    /// (<c>/api/sales/{id}/details/{detailId}</c>) queda clasificado por la regla de su registro padre: el servicio comprueba que el
    /// hijo pertenezca a ese padre.
    /// </summary>
    public static (BranchRecordKind? Kind, bool Classified) RouteRule(string pattern, string param)
    {
        int best = -1;
        BranchRecordKind? kind = null;
        bool child = false;
        foreach ((string prefix, string p, BranchRecordKind k) in Routes)
        {
            if (!pattern.StartsWith(prefix, StringComparison.Ordinal)) continue;
            if (p != param) { child |= prefix.Contains('{'); continue; }
            if (prefix.Length > best) (best, kind) = (prefix.Length, k);
        }
        foreach (string prefix in ClinicWideRoutes.Keys)
            if (pattern.StartsWith(prefix, StringComparison.Ordinal) && prefix.Length > best)
                (best, kind) = (prefix.Length, null);
        return (kind, best >= 0 || child);
    }

    public static BranchRecordKind? Reference(Type owner, string property) =>
        References.GetValueOrDefault($"{owner.Name}.{property}") ?? References.GetValueOrDefault(property);

    // ---- Inventario de ids de cada endpoint (lo usan el filtro y la verificación de arranque) ----

    /// <summary>Parámetros con id del manejador: los de la ruta (guid o «…Id») y el «id» de la query.</summary>
    internal static IEnumerable<(ParameterInfo Parameter, int Index)> IdParameters(RoutePattern pattern, MethodInfo handler)
    {
        ParameterInfo[] parameters = handler.GetParameters();
        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo p = parameters[i];
            if (!IsGuid(p.ParameterType)) continue;
            bool inRoute = pattern.GetParameter(p.Name!) is not null;
            if (inRoute || string.Equals(p.Name, "id", StringComparison.Ordinal)) yield return (p, i);
        }
    }

    /// <summary>Propiedades «Id»/«…Id» de tipo Guid de un cuerpo, con su camino (hasta dos niveles, también en listas).</summary>
    internal static IEnumerable<(Type Owner, PropertyInfo Property, string Path, Func<object, IEnumerable<Guid>> Read)> BodyIds(Type type)
    {
        return Walk(type, type.Name, 0, o => [o]);

        static IEnumerable<(Type, PropertyInfo, string, Func<object, IEnumerable<Guid>>)> Walk(Type t, string path, int depth,
            Func<object, IEnumerable<object>> parents)
        {
            if (depth > 2) yield break;
            foreach (PropertyInfo prop in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.GetIndexParameters().Length > 0) continue;
                Func<object, IEnumerable<object>> owners = parents;
                if ((prop.Name == "Id" || prop.Name.EndsWith("Id", StringComparison.Ordinal)) && IsGuid(prop.PropertyType))
                {
                    PropertyInfo captured = prop;
                    yield return (t, prop, $"{path}.{prop.Name}", o => owners(o).Select(x => captured.GetValue(x))
                        .OfType<Guid>());
                    continue;
                }
                Type? element = ElementType(prop.PropertyType);
                Type inner = element ?? prop.PropertyType;
                if (!IsBody(inner)) continue;
                PropertyInfo nav = prop;
                Func<object, IEnumerable<object>> children = element is null
                    ? o => owners(o).Select(x => nav.GetValue(x)).OfType<object>()
                    : o => owners(o).Select(x => nav.GetValue(x)).OfType<IEnumerable>().SelectMany(e => e.Cast<object>()).OfType<object>();
                foreach (var nested in Walk(inner, $"{path}.{prop.Name}", depth + 1, children)) yield return nested;
            }
        }
    }

    internal static bool IsGuid(Type t) => (Nullable.GetUnderlyingType(t) ?? t) == typeof(Guid);

    internal static Type? ElementType(Type t) =>
        t == typeof(string) ? null
        : t.IsArray ? t.GetElementType()
        : typeof(IEnumerable).IsAssignableFrom(t) && t.IsGenericType ? t.GetGenericArguments()[0]
        : null;

    /// <summary>Tipos de cuerpo: clases y records del proyecto (no servicios, ni tipos del framework).</summary>
    internal static bool IsBody(Type t) =>
        t.IsClass && t != typeof(string) && t.Namespace?.StartsWith("VetSaas.Modules", StringComparison.Ordinal) == true
        && !t.IsInterface && !t.IsAbstract;
}

/// <summary>
/// Filtro común a todos los endpoints de los módulos: antes del manejador, compara la sucursal del registro pedido por id y de cada
/// referencia del cuerpo con el alcance del usuario (<see cref="IBranchScope.EnsureRecordAsync"/>). Fuera de alcance → 404.
/// Las rutas públicas y de plataforma no tienen alcance de clínica y quedan fuera.
/// </summary>
public static class BranchRecordFilter
{
    private sealed record Check(BranchRecordKind Kind, Func<EndpointFilterInvocationContext, IEnumerable<Guid>> Ids);

    private static readonly ConcurrentDictionary<RouteEndpoint, Check[]> RoutePlans = new();

    public static EndpointFilterDelegate Factory(EndpointFilterFactoryContext factory, EndpointFilterDelegate next)
    {
        MethodInfo handler = factory.MethodInfo;
        ParameterInfo[] parameters = handler.GetParameters();
        var bodyChecks = new List<Check>();
        for (int i = 0; i < parameters.Length; i++)
        {
            if (!BranchRecords.IsBody(parameters[i].ParameterType)) continue;
            int index = i;
            foreach ((Type owner, PropertyInfo property, _, Func<object, IEnumerable<Guid>> read) in BranchRecords.BodyIds(parameters[i].ParameterType))
                if (BranchRecords.Reference(owner, property.Name) is { } kind)
                    bodyChecks.Add(new Check(kind, ctx => ctx.Arguments[index] is { } body ? read(body) : []));
        }
        bool anyIdParameter = parameters.Any(p => BranchRecords.IsGuid(p.ParameterType));
        if (bodyChecks.Count == 0 && !anyIdParameter) return next;

        return async context =>
        {
            HttpContext http = context.HttpContext;
            if (http.GetEndpoint() is RouteEndpoint endpoint
                && EndpointCatalog.Find(http.Request.Method, endpoint) is { Kind: not AccessKind.Public and not AccessKind.Platform }
                && http.User.Identity?.IsAuthenticated == true)
            {
                Check[] routeChecks = RoutePlans.GetOrAdd(endpoint, e => RoutePlan(e, handler));
                if (routeChecks.Length > 0 || bodyChecks.Count > 0)
                {
                    IBranchScope scope = http.RequestServices.GetRequiredService<IBranchScope>();
                    foreach (Check check in routeChecks.Concat(bodyChecks))
                        foreach (Guid id in check.Ids(context).Distinct())
                            await scope.EnsureRecordAsync(check.Kind, id, http.RequestAborted);
                }
            }
            return await next(context);
        };
    }

    private static Check[] RoutePlan(RouteEndpoint endpoint, MethodInfo handler)
    {
        string pattern = endpoint.RoutePattern.RawText ?? "";
        var checks = new List<Check>();
        foreach ((ParameterInfo p, int index) in BranchRecords.IdParameters(endpoint.RoutePattern, handler))
            if (BranchRecords.RouteRule(pattern, p.Name!).Kind is { } kind)
                checks.Add(new Check(kind, ctx => ctx.Arguments[index] is Guid id ? [id] : []));
        return checks.ToArray();
    }
}

/// <summary>
/// Verificación de arranque: todo id de un endpoint de clínica (en la ruta, el «id» de la query o un «…Id» del cuerpo) debe estar
/// clasificado en <see cref="BranchRecords"/>: registro de una sucursal (se comprueba) o de toda la clínica (con motivo). Los ids de
/// sucursal los cubre <see cref="BranchScopeGuard"/>. Si falta uno, <b>la API no arranca</b>.
/// </summary>
public static class BranchRecordGuard
{
    public static IReadOnlyList<string> Problems(IEnumerable<Endpoint> endpoints)
    {
        List<string> problems = [];
        var bodyTypes = new HashSet<Type>();
        foreach ((string key, RouteEndpoint endpoint) in EndpointCatalog.Enumerate(endpoints))
        {
            if (endpoint.Metadata.GetMetadata<MethodInfo>() is not { } handler) continue;
            // Las rutas sin clasificar en el mapa de acceso ya las rechaza EndpointAccessGuard: aquí cuentan como de clínica.
            if (EndpointCatalog.Find(key[..key.IndexOf(' ')], endpoint) is { Kind: AccessKind.Public or AccessKind.Platform }) continue;
            string pattern = endpoint.RoutePattern.RawText ?? "";
            foreach ((ParameterInfo p, _) in BranchRecords.IdParameters(endpoint.RoutePattern, handler))
            {
                if (IsBranchName(p.Name!)) continue;
                if (!BranchRecords.RouteRule(pattern, p.Name!).Classified)
                    problems.Add($"{key}: el id «{p.Name}» no está clasificado en BranchRecords.Routes ni en ClinicWideRoutes");
            }
            foreach (ParameterInfo p in handler.GetParameters().Where(p => BranchRecords.IsBody(p.ParameterType)))
                bodyTypes.Add(p.ParameterType);
        }
        foreach (Type body in bodyTypes.OrderBy(t => t.Name, StringComparer.Ordinal))
            foreach ((Type owner, PropertyInfo property, string path, _) in BranchRecords.BodyIds(body))
            {
                if (IsBranchName(property.Name)) continue;
                if (BranchRecords.Reference(owner, property.Name) is null && !BranchRecords.ClinicWideReferences.ContainsKey(property.Name))
                    problems.Add($"{path}: «{property.Name}» no está clasificado en BranchRecords.References ni en ClinicWideReferences");
            }
        return problems.Distinct().ToList();
    }

    public static void Verify(IEnumerable<Endpoint> endpoints)
    {
        IReadOnlyList<string> problems = Problems(endpoints);
        if (problems.Count > 0)
            throw new InvalidOperationException(
                "Alcance por sucursal de los registros (BranchRecordGuard): todo id debe estar clasificado:\n  " + string.Join("\n  ", problems));
    }

    private static bool IsBranchName(string name) =>
        name.Equals("branchId", StringComparison.OrdinalIgnoreCase) || name.EndsWith("BranchId", StringComparison.Ordinal);
}
