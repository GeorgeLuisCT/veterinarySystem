using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetSaas.Shared.Infrastructure.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class PermissionsAuditTimeZone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "roles",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60);

            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "roles",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "roles",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_system",
                table: "roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<List<string>>(
                name: "permissions",
                table: "roles",
                type: "text[]",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "time_zone",
                table: "branches",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "America/Lima");

            // Roles: el antiguo enum (columna name) pasa a ser el código estable; el nombre queda en español y los permisos los pone
            // el seeder (permissions NULL = de fábrica), reproduciendo lo que cada rol podía hacer.
            migrationBuilder.Sql("""
                UPDATE roles SET code = name, is_system = true;
                UPDATE roles SET name = CASE code
                    WHEN 'ROLE_ADMIN' THEN 'Administrador' WHEN 'ROLE_USER' THEN 'Usuario'
                    WHEN 'ROLE_VETERINARIAN' THEN 'Veterinario' WHEN 'ROLE_ASSISTANT' THEN 'Asistente'
                    WHEN 'ROLE_RECEPTIONIST' THEN 'Recepcionista' WHEN 'ROLE_MANAGER' THEN 'Gerente'
                    WHEN 'ROLE_GROOMER' THEN 'Peluquero' WHEN 'ROLE_SUPERVISOR' THEN 'Supervisor'
                    WHEN 'ROLE_WAREHOUSE' THEN 'Encargado de almacén' WHEN 'ROLE_CASHIER' THEN 'Cajero' ELSE code END;
                """);

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    @event = table.Column<string>(name: "event", type: "character varying(80)", maxLength: 80, nullable: false),
                    category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    entity_id = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    actor_user_id = table.Column<long>(type: "bigint", nullable: true),
                    actor_email = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    impersonated_by = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    before = table.Column<string>(type: "jsonb", nullable: true),
                    after = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_logs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_roles_code",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_actor_user_id",
                table: "audit_logs",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_entity_type_entity_id",
                table: "audit_logs",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_event",
                table: "audit_logs",
                column: "event");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_occurred_at",
                table: "audit_logs",
                column: "occurred_at");

            // Solo de anexado (ADR 0003 §7): ni UPDATE ni DELETE ni TRUNCATE, ni siquiera con acceso directo a la base.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION audit_logs_append_only() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'audit_logs es solo de anexado: % no está permitido', TG_OP USING ERRCODE = 'insufficient_privilege';
                END $$;
                CREATE TRIGGER audit_logs_no_update_delete BEFORE UPDATE OR DELETE ON audit_logs
                    FOR EACH ROW EXECUTE FUNCTION audit_logs_append_only();
                CREATE TRIGGER audit_logs_no_truncate BEFORE TRUNCATE ON audit_logs
                    FOR EACH STATEMENT EXECUTE FUNCTION audit_logs_append_only();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS audit_logs_append_only();");
            migrationBuilder.Sql("UPDATE roles SET name = code;");

            migrationBuilder.DropIndex(
                name: "ix_roles_code",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "code",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "description",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "is_system",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "permissions",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "time_zone",
                table: "branches");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "roles",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(80)",
                oldMaxLength: 80);
        }
    }
}
