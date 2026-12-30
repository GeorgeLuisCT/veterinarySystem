using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Tests
{
    /// <summary>
    /// Registros por id y referencias del cuerpo (<see cref="BranchRecords"/>): un registro de otra sede responde 404 (no 403, para no
    /// revelar que existe), al leerlo y al escribir sobre él; los traslados exigen el origen y aceptan cualquier destino de la clínica.
    /// </summary>
    public sealed partial class BranchScopeTests
    {
        private sealed record Records(Guid Cage, Guid CashSession, Guid Attention, Guid ClinicalAttention, Guid Hospitalization,
            Guid Appointment, Guid Employee);

        private static Guid IdOf(JsonElement body) =>
            body.TryGetProperty("id", out JsonElement id) ? id.GetGuid()
            : body.TryGetProperty("data", out JsonElement data) && data.TryGetProperty("id", out JsonElement nested) ? nested.GetGuid()
            : throw new InvalidOperationException("Respuesta sin id: " + body);

        private async Task<Guid> CreateAsync(string token, string url, object body)
        {
            var (response, json) = await _api.PostAsync(url, body, bearer: token);
            Assert.True(response.IsSuccessStatusCode, $"{url}: {(int)response.StatusCode} {json}");
            return IdOf(json);
        }

        private async Task<Guid> EmployeeAsync(string admin, Guid branch)
        {
            string suffix = Guid.NewGuid().ToString("N")[..8];
            return await CreateAsync(admin, "/api/employees/create", new
            {
                firstName = "Registro", lastName = suffix, email = $"r{suffix}@clinica-a.pe", phoneNumber = "999000444", burden = "Pruebas",
                branchIds = new[] { branch },
            });
        }

        /// <summary>Un registro de cada tipo en la sucursal indicada, creados por el administrador.</summary>
        private async Task<Records> RecordsAsync(string admin, Guid branch)
        {
            string suffix = Guid.NewGuid().ToString("N")[..8];
            Guid employee = await EmployeeAsync(admin, branch);
            JsonElement documentTypes = await _api.GetAsync("/api/document-types", admin);
            Guid documentType = documentTypes.EnumerateArray().First().GetProperty("id").GetGuid();
            Guid customer = await CreateAsync(admin, "/api/customers/create",
                new { name = "Cliente " + suffix, documentTypeId = documentType, documentNumber = suffix });
            Guid animal = await CreateAsync(admin, "/api/animals/create",
                new { name = "Paciente " + suffix, ownerId = customer, species = "CANINE", birthDate = "2020-01-01" });
            Guid service = await CreateAsync(admin, "/api/clinical-services",
                new { name = "Consulta " + suffix, clinicalServiceCategory = "CONSULTATION", price = 10 });
            Guid cage = await CreateAsync(admin, "/api/cages", new { name = "Jaula " + suffix, size = "MEDIUM", branchId = branch });
            Guid attention = await CreateAsync(admin, "/api/attentions", new
            {
                branchId = branch, animalId = animal, attendingEmployeeId = employee, checkInTime = DateTime.UtcNow, type = "CLINIC",
                status = "WAITING", clinicalServiceId = service,
            });
            var (clinicalCreated, clinicalBody) = await _api.PostAsync("/api/clinical-attentions", new { attentionId = attention }, bearer: admin);
            Assert.True(clinicalCreated.IsSuccessStatusCode, clinicalBody.ToString());
            Guid clinical = clinicalBody.GetProperty("clinicalAttentionId").GetGuid();
            Guid hospitalization = await CreateAsync(admin, "/api/hospitalizations",
                new { animalId = animal, cageId = cage, clinicalServiceId = service, admissionTiming = "NONE", admissionNotes = "Observación" });
            Guid appointment = await CreateAsync(admin, "/api/appointments/clinical", new
            {
                animalId = animal, branchId = branch, clinicalServiceId = service, veterinarianId = employee,
                startDateTime = DateTime.UtcNow.AddDays(30 + Random.Shared.Next(300)).Date.AddHours(15), estimatedDurationMinutes = 30,
            });

            // Caja: la abierta de la sucursal, o se abre una.
            var (active, session) = await SendAsync(HttpMethod.Get, $"/api/cash-sessions/active?branchId={branch}", admin);
            Guid cash;
            if (active == HttpStatusCode.OK && session.ValueKind == JsonValueKind.Object && session.TryGetProperty("session", out JsonElement s)
                && s.ValueKind == JsonValueKind.Object)
                cash = s.GetProperty("id").GetGuid();
            else
            {
                JsonElement me = await _api.GetAsync("/api/auth/me", admin);
                cash = await CreateAsync(admin, "/api/cash-sessions",
                    new { branchId = branch, cashierId = me.GetProperty("userId").GetGuid(), openingAmount = 10 });
            }
            return new Records(cage, cash, attention, clinical, hospitalization, appointment, employee);
        }

        private static void AssertHidden((HttpStatusCode Status, JsonElement Body) r, string what)
        {
            Assert.True(r.Status == HttpStatusCode.NotFound, $"{what}: {(int)r.Status} {r.Body}");
            Assert.Equal("NOT_FOUND", r.Body.GetProperty("code").GetString());
        }

        /// <summary>
        /// Recorre TODAS las rutas con id de <see cref="BranchRecords.Routes"/> cuyo tipo de registro se creó en la sede ajena: el usuario de
        /// una sola sede (con todos los permisos salvo administrar sucursales) recibe 404 en cada una, también al escribir, y nada cambia.
        /// </summary>
        [Fact]
        public async Task Cada_endpoint_por_id_responde_404_con_un_registro_de_otra_sede()
        {
            Setup s = await SetupAsync();
            Records foreign = await RecordsAsync(s.Admin, s.B);
            string token = await UserAsync(s.Admin, await AlmostAllRoleAsync(s.Admin), s.A);

            var ids = new Dictionary<BranchRecordKind, Guid>
            {
                [BranchRecords.Cage] = foreign.Cage,
                [BranchRecords.CashSession] = foreign.CashSession,
                [BranchRecords.Attention] = foreign.Attention,
                [BranchRecords.ClinicalAttention] = foreign.ClinicalAttention,
                [BranchRecords.Hospitalization] = foreign.Hospitalization,
                [BranchRecords.Appointment] = foreign.Appointment,
                [BranchRecords.Employee] = foreign.Employee,
            };

            IEnumerable<Endpoint> endpoints = _api.Services.GetRequiredService<EndpointDataSource>().Endpoints;
            List<string> failures = [];
            int checkedRoutes = 0;
            foreach ((string key, RouteEndpoint endpoint) in EndpointCatalog.Enumerate(endpoints))
            {
                string pattern = endpoint.RoutePattern.RawText ?? "";
                var parameters = endpoint.Metadata.GetMetadata<System.Reflection.MethodInfo>()?.GetParameters() ?? [];
                foreach (var p in parameters.Where(p => p.Name is not null))
                {
                    if (BranchRecords.RouteRule(pattern, p.Name!).Kind is not { } kind || !ids.TryGetValue(kind, out Guid id)) continue;
                    if (endpoint.RoutePattern.GetParameter(p.Name!) is null && p.Name != "id") continue;
                    string[] parts = key.Split(' ', 2);
                    string path = TemplateParams().Replace(parts[1], m =>
                        m.Value.StartsWith("{" + p.Name, StringComparison.Ordinal) ? id.ToString()
                        : m.Value.Contains(":guid") ? Guid.NewGuid().ToString() : "x");
                    if (endpoint.RoutePattern.GetParameter(p.Name!) is null) path += $"?{p.Name}={id}";
                    var method = new HttpMethod(parts[0]);
                    var r = await SendAsync(method, path, token, method == HttpMethod.Get || method == HttpMethod.Delete ? null : new { });
                    checkedRoutes++;
                    if (r.Status != HttpStatusCode.NotFound || r.Body.GetProperty("code").GetString() != "NOT_FOUND")
                        failures.Add($"{key} ({path}) con registro de otra sede → {(int)r.Status} {r.Body}");
                }
            }
            Assert.True(checkedRoutes >= 25, $"se esperaban al menos 25 rutas con id de estos tipos, se probaron {checkedRoutes}");
            Assert.True(failures.Count == 0, string.Join("\n", failures));

            // Nada cambió: la cita sigue programada, la jaula existe, el empleado sigue activo en su sede.
            Assert.Equal(1L, await _api.ScalarAsync(
                $"SELECT count(*) FROM {ApiFixture.TenantSchema}.cages WHERE id = @id", ("id", foreign.Cage)) is long c ? c : -1);
            Assert.Equal(1L, await _api.ScalarAsync(
                $"SELECT count(*) FROM {ApiFixture.TenantSchema}.employee_branch WHERE employee_id = @id AND active", ("id", foreign.Employee))
                is long e ? e : -1);

            // El administrador sí los ve.
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/cages/{foreign.Cage}", s.Admin)).Status);
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/attentions/{foreign.Attention}", s.Admin)).Status);
        }

        [Fact]
        public async Task Registro_de_su_sede_se_lee_y_el_de_otra_responde_404_tambien_con_dos_sedes()
        {
            Setup s = await SetupAsync();
            Records inA = await RecordsAsync(s.Admin, s.A);
            Records inC = await RecordsAsync(s.Admin, s.C);
            string manager = await UserAsync(s.Admin, SystemRoles.Manager, s.A, s.B);

            foreach (string url in new[]
                     {
                         $"/api/cages/{inA.Cage}", $"/api/attentions/{inA.Attention}", $"/api/clinical-attentions/{inA.ClinicalAttention}",
                         $"/api/hospitalizations/{inA.Hospitalization}", $"/api/appointments/{inA.Appointment}",
                         $"/api/cash-sessions/{inA.CashSession}", $"/api/employees/get?id={inA.Employee}",
                     })
            {
                var r = await SendAsync(HttpMethod.Get, url, manager);
                Assert.True(r.Status == HttpStatusCode.OK, $"{url} propio: {(int)r.Status} {r.Body}");
            }
            AssertHidden(await SendAsync(HttpMethod.Get, $"/api/cages/{inC.Cage}", manager), "jaula de C");
            AssertHidden(await SendAsync(HttpMethod.Get, $"/api/hospitalizations/{inC.Hospitalization}", manager), "hospitalización de C");
            AssertHidden(await SendAsync(HttpMethod.Get, $"/api/employees/get?id={inC.Employee}", manager), "empleado de C");
            // Un id inexistente sigue respondiendo el 404 de siempre (mismo código: no se distingue de «es de otra sede»).
            AssertHidden(await SendAsync(HttpMethod.Get, $"/api/cages/{Guid.NewGuid()}", manager), "jaula inexistente");
        }

        [Fact]
        public async Task Referencias_del_cuerpo_de_otra_sede_responden_404()
        {
            Setup s = await SetupAsync();
            Records inB = await RecordsAsync(s.Admin, s.B);
            Records inA = await RecordsAsync(s.Admin, s.A);
            string manager = await UserAsync(s.Admin, SystemRoles.Manager, s.A);

            // Hospitalizar en una jaula de otra sede, o colgar una atención clínica de una atención ajena.
            AssertHidden(await SendAsync(HttpMethod.Post, "/api/hospitalizations", manager,
                new { animalId = Guid.NewGuid(), cageId = inB.Cage, admissionTiming = "NONE", admissionNotes = "x" }), "jaula de otra sede");
            AssertHidden(await SendAsync(HttpMethod.Post, "/api/clinical-attentions", manager, new { attentionId = inB.Attention }),
                "atención de otra sede");
            AssertHidden(await SendAsync(HttpMethod.Post, "/api/attentions/from-appointment", manager,
                new { appointmentId = inB.Appointment, attendingEmployeeId = inA.Employee, checkInTime = DateTime.UtcNow }), "cita de otra sede");
            Assert.Equal(0L, await _api.ScalarAsync(
                $"SELECT count(*) FROM {ApiFixture.TenantSchema}.clinical_attention WHERE attention_id = @id AND id <> @own",
                ("id", inB.Attention), ("own", inB.ClinicalAttention)) is long n ? n : -1);

            // Con la referencia propia, el control deja pasar (el servicio responde lo que corresponda, nunca 404 de alcance).
            var own = await SendAsync(HttpMethod.Post, "/api/clinical-attentions", manager, new { attentionId = inA.Attention });
            Assert.NotEqual(HttpStatusCode.NotFound, own.Status);
        }

        [Fact]
        public async Task Traslado_exige_el_origen_y_acepta_cualquier_destino_de_la_clinica()
        {
            Setup s = await SetupAsync();
            string suffix = Guid.NewGuid().ToString("N")[..8];
            var (_, category) = await _api.PostAsync("/api/products/categories", new { name = "Cat " + suffix }, bearer: s.Admin);
            Guid product = await CreateAsync(s.Admin, "/api/products/create", new
            {
                name = "Producto " + suffix, description = "Pruebas", minStock = 0, categoryId = IdOf(category), sku = "SKU" + suffix,
                presentation = "BOX", baseUnitType = "UNIT", mainUnitType = "UNIT", standardPrice = 5, contentTotal = 1,
                branchIds = new[] { s.A, s.B, s.C },
            });
            Guid supplier = await CreateAsync(s.Admin, "/api/suppliers/create",
                new { name = "Proveedor " + suffix, ruc = "20" + suffix[..8].Replace('a', '1'), supplierType = "COMPANY" });
            await CreateAsync(s.Admin, "/api/inventory-movements/purchase", new
            {
                branchId = s.A, supplierId = supplier, date = DateTime.UtcNow, description = "Compra",
                products = new[] { new { productId = product, batchNumber = "L" + suffix, quantity = 10, unitType = "UNIT", unitCost = 1 } },
            });
            JsonElement batches = await _api.GetAsync($"/api/inventory-movements/batches/search?productId={product}&query=L", s.Admin);
            Guid batch = batches.EnumerateArray().First().GetProperty("id").GetGuid();
            object Transfer(Guid from, Guid to) => new
            {
                sourceBranchId = from, targetBranchId = to, description = "Traslado",
                products = new[] { new { productId = product, batchId = batch, quantity = 1, unitType = "UNIT" } },
            };

            // Usuario solo de A: traslada de A a C (destino que no es suyo) → sí.
            string fromA = await UserAsync(s.Admin, SystemRoles.Manager, s.A);
            var (ok, movement) = await SendAsync(HttpMethod.Post, "/api/inventory-movements/transfer", fromA, Transfer(s.A, s.C));
            Assert.True(ok == HttpStatusCode.OK, movement.ToString());
            Guid movementId = IdOf(movement);

            // Origen ajeno → 403; destino inexistente → 404.
            AssertForeign(await SendAsync(HttpMethod.Post, "/api/inventory-movements/transfer", fromA, Transfer(s.B, s.A)), "origen ajeno");
            AssertHidden(await SendAsync(HttpMethod.Post, "/api/inventory-movements/transfer", fromA, Transfer(s.A, Guid.NewGuid())),
                "destino inexistente");

            // El traslado lo ven el origen y el destino; una tercera sede no.
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/inventory-movements/{movementId}", fromA)).Status);
            string inC = await UserAsync(s.Admin, SystemRoles.Manager, s.C);
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/inventory-movements/{movementId}", inC)).Status);
            string inB = await UserAsync(s.Admin, SystemRoles.Manager, s.B);
            AssertHidden(await SendAsync(HttpMethod.Get, $"/api/inventory-movements/{movementId}", inB), "traslado entre A y C visto desde B");

            // El producto muestra solo las existencias de las sedes del usuario.
            JsonElement detail = await _api.GetAsync($"/api/products/get?id={product}", inB);
            List<Guid> shown = detail.GetProperty("branchStocks").EnumerateArray().Select(b => b.GetProperty("branchId").GetGuid()).ToList();
            Assert.Equal([s.B], shown);
        }

        [Fact]
        public void La_verificacion_de_arranque_falla_si_un_id_queda_sin_clasificar()
        {
            IEnumerable<Endpoint> real = _api.Services.GetRequiredService<EndpointDataSource>().Endpoints.ToList();
            BranchRecordGuard.Verify(real);

            var builder = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse("/api/sin-clasificar/{id:guid}"), 0);
            builder.Metadata.Add(new HttpMethodMetadata(["GET"]));
            builder.Metadata.Add(typeof(BranchScopeTests).GetMethod(nameof(SinClasificar),
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!);
            var error = Assert.Throws<InvalidOperationException>(() => BranchRecordGuard.Verify(real.Append(builder.Build())));
            Assert.Contains("GET /api/sin-clasificar/{id:guid}: el id «id» no está clasificado", error.Message);

            // Un cuerpo con un «…Id» desconocido sí la hace fallar.
            var withBody = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse("/api/cages"), 0);
            withBody.Metadata.Add(new HttpMethodMetadata(["POST"]));
            withBody.Metadata.Add(typeof(BranchScopeTests).GetMethod(nameof(ConCuerpo),
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!);
            var failure = Assert.Throws<InvalidOperationException>(() => BranchRecordGuard.Verify(real.Append(withBody.Build())));
            Assert.Contains("«KennelId» no está clasificado", failure.Message);
        }

        private static void SinClasificar(Guid id) { }

        private static void ConCuerpo(VetSaas.Modules.Testing.KennelBody body) { }

        private async Task<List<Guid>> EmployeeIdsAsync(string token, string query)
        {
            var (status, page) = await SendAsync(HttpMethod.Get, "/api/employees?size=500&" + query, token);
            Assert.True(status == HttpStatusCode.OK, page.ToString());
            return page.GetProperty("content").EnumerateArray().Select(e => e.GetProperty("id").GetGuid()).ToList();
        }

        private async Task<bool> ActiveInAsync(Guid employee, Guid branch) =>
            await _api.ScalarAsync($"SELECT active FROM {ApiFixture.TenantSchema}.employee_branch WHERE employee_id = @e AND branch_id = @b",
                ("e", employee), ("b", branch)) is true;

        /// <summary>
        /// Decisión del orquestador: activar o restaurar a un empleado en una sede exige que ya sea de alguna sede del usuario (o
        /// <c>branches.manage</c>); quien no está activo en ninguna sede del usuario no aparece en sus listas, ni entre los inactivos.
        /// </summary>
        [Fact]
        public async Task Un_gerente_no_activa_en_su_sede_a_un_empleado_de_otra_sede()
        {
            Setup s = await SetupAsync();
            Guid onlyC = await EmployeeAsync(s.Admin, s.C);
            Guid inA = await EmployeeAsync(s.Admin, s.A);
            string single = await UserAsync(s.Admin, SystemRoles.Manager, s.A);
            string both = await UserAsync(s.Admin, SystemRoles.Manager, s.A, s.B);

            // Listas: el de C no aparece, ni activo ni inactivo; el de A sí (y figura como inactivo en B para quien tiene A y B).
            Assert.DoesNotContain(onlyC, await EmployeeIdsAsync(single, $"branchId={s.A}"));
            Assert.DoesNotContain(onlyC, await EmployeeIdsAsync(single, $"branchId={s.A}&active=false"));
            Assert.DoesNotContain(onlyC, await EmployeeIdsAsync(both, $"branchId={s.B}&active=false"));
            Assert.Contains(inA, await EmployeeIdsAsync(single, $"branchId={s.A}&active=true"));
            Assert.Contains(inA, await EmployeeIdsAsync(both, $"branchId={s.B}&active=false"));
            var (quickStatus, quick) = await SendAsync(HttpMethod.Get, "/api/employees/quick-search?name=Registro", single);
            Assert.Equal(HttpStatusCode.OK, quickStatus);
            Assert.DoesNotContain(onlyC, quick.EnumerateArray().Select(e => e.GetProperty("id").GetGuid()));

            // Activarlo en su sede: 404 y el vínculo sigue inactivo; desactivarlo tampoco.
            AssertHidden(await SendAsync(HttpMethod.Put, $"/api/employees/restore?id={onlyC}&branchId={s.A}", single), "activar empleado de C");
            AssertHidden(await SendAsync(HttpMethod.Delete, $"/api/employees/soft-delete?id={onlyC}&branchId={s.A}", single),
                "desactivar empleado de C");
            Assert.False(await ActiveInAsync(onlyC, s.A));

            // Del suyo sí: quien tiene A y B activa en B al empleado de A.
            var (restored, body) = await SendAsync(HttpMethod.Put, $"/api/employees/restore?id={inA}&branchId={s.B}", both);
            Assert.True(restored == HttpStatusCode.OK, body.ToString());
            Assert.True(await ActiveInAsync(inA, s.B));

            // Dado de baja en la única sede del gerente, ya no es de ninguna sede suya: desaparece y no lo puede reactivar.
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Delete, $"/api/employees/soft-delete?id={inA}&branchId={s.A}", single)).Status);
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Delete, $"/api/employees/soft-delete?id={inA}&branchId={s.B}", both)).Status);
            Assert.DoesNotContain(inA, await EmployeeIdsAsync(single, $"branchId={s.A}&active=false"));
            AssertHidden(await SendAsync(HttpMethod.Put, $"/api/employees/restore?id={inA}&branchId={s.A}", single), "reactivar sin sede propia");

            // El administrador (branches.manage) sí puede.
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/employees/restore?id={onlyC}&branchId={s.A}", s.Admin)).Status);
            Assert.True(await ActiveInAsync(onlyC, s.A));
            Assert.Contains(onlyC, await EmployeeIdsAsync(s.Admin, $"branchId={Nil}&active=false"));
        }

        /// <summary>El alta de hospitalización responde con la hospitalización (no con la jaula) y se lee aunque no tenga servicio clínico.</summary>
        [Fact]
        public async Task Alta_de_hospitalizacion_devuelve_la_hospitalizacion_y_se_lee_sin_servicio_clinico()
        {
            Setup s = await SetupAsync();
            string suffix = Guid.NewGuid().ToString("N")[..8];
            JsonElement documentTypes = await _api.GetAsync("/api/document-types", s.Admin);
            Guid customer = await CreateAsync(s.Admin, "/api/customers/create", new
            {
                name = "Cliente " + suffix, documentTypeId = documentTypes.EnumerateArray().First().GetProperty("id").GetGuid(),
                documentNumber = suffix,
            });
            Guid animal = await CreateAsync(s.Admin, "/api/animals/create",
                new { name = "Paciente " + suffix, ownerId = customer, species = "CANINE", birthDate = "2020-01-01" });
            Guid cage = await CreateAsync(s.Admin, "/api/cages", new { name = "Jaula " + suffix, size = "MEDIUM", branchId = s.A });

            var (created, body) = await _api.PostAsync("/api/hospitalizations",
                new { animalId = animal, cageId = cage, admissionTiming = "NONE", admissionNotes = "Sin servicio" }, bearer: s.Admin);
            Assert.True(created.StatusCode == HttpStatusCode.Created, body.ToString());
            Guid stored = (Guid)(await _api.ScalarAsync(
                $"SELECT id FROM {ApiFixture.TenantSchema}.hospitalizations WHERE cage_id = @cage", ("cage", cage)))!;
            Assert.Equal(stored, body.GetProperty("id").GetGuid());
            Assert.Equal(cage, body.GetProperty("cageId").GetGuid());
            Assert.Equal(animal, body.GetProperty("animalId").GetGuid());
            Assert.Equal("ADMITTED", body.GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, body.GetProperty("clinicalServiceId").ValueKind);

            JsonElement read = await _api.GetAsync($"/api/hospitalizations/{stored}", s.Admin);
            Assert.Equal(stored, read.GetProperty("id").GetGuid());
            Assert.Equal(JsonValueKind.Null, read.GetProperty("clinicalServiceId").ValueKind);
        }

        /// <summary>Las consultas de sucursal de cada tipo de registro se traducen a SQL en PostgreSQL real.</summary>
        [Fact]
        public async Task Cada_tipo_de_registro_lee_su_sucursal_en_postgresql()
        {
            await using AsyncServiceScope scope = _api.Services.CreateAsyncScope();
            TenantInfo tenant = (await scope.ServiceProvider.GetRequiredService<ITenantRegistry>().FindBySlugAsync(ApiFixture.Tenant))!;
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Use(tenant);
            TenantDbContext db = scope.ServiceProvider.GetRequiredService<TenantDbContext>();
            var kinds = typeof(BranchRecords).GetFields().Where(f => f.FieldType == typeof(BranchRecordKind))
                .Select(f => (BranchRecordKind)f.GetValue(null)!).ToList();
            Assert.True(kinds.Count >= 17);
            foreach (BranchRecordKind kind in kinds)
                Assert.Empty(await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(kind.Branches(db, Guid.NewGuid())));
        }
    }

}

namespace VetSaas.Modules.Testing
{
    /// <summary>Cuerpo de prueba con una referencia sin clasificar (la verificación de arranque debe detectarla).</summary>
    public sealed record KennelBody(System.Guid? KennelId);
}
