using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetSaas.Shared.Infrastructure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class PlatformPhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "contact_email",
                schema: "platform",
                table: "tenants",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_phone",
                schema: "platform",
                table: "tenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "internal_notes",
                schema: "platform",
                table: "tenants",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ruc",
                schema: "platform",
                table: "tenants",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "sessions_revoked_at",
                schema: "platform",
                table: "tenants",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "suspended_at",
                schema: "platform",
                table: "tenants",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "suspension_reason",
                schema: "platform",
                table: "tenants",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "trial_ends_at",
                schema: "platform",
                table: "tenants",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_login_at",
                schema: "platform",
                table: "platform_admins",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "role",
                schema: "platform",
                table: "platform_admins",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "OWNER");

            migrationBuilder.AddColumn<DateTime>(
                name: "sessions_revoked_at",
                schema: "platform",
                table: "platform_admins",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "totp_enabled",
                schema: "platform",
                table: "platform_admins",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "totp_secret",
                schema: "platform",
                table: "platform_admins",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "platform_audit_logs",
                schema: "platform",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_email = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    action = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    target_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    target_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    metadata = table.Column<string>(type: "jsonb", nullable: true),
                    ip_address = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_platform_audit_logs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_platform_audit_logs_created_at",
                schema: "platform",
                table: "platform_audit_logs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_platform_audit_logs_tenant_id_created_at",
                schema: "platform",
                table: "platform_audit_logs",
                columns: new[] { "tenant_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "platform_audit_logs",
                schema: "platform");

            migrationBuilder.DropColumn(
                name: "contact_email",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "contact_phone",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "internal_notes",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "ruc",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "sessions_revoked_at",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "suspended_at",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "suspension_reason",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "trial_ends_at",
                schema: "platform",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "last_login_at",
                schema: "platform",
                table: "platform_admins");

            migrationBuilder.DropColumn(
                name: "role",
                schema: "platform",
                table: "platform_admins");

            migrationBuilder.DropColumn(
                name: "sessions_revoked_at",
                schema: "platform",
                table: "platform_admins");

            migrationBuilder.DropColumn(
                name: "totp_enabled",
                schema: "platform",
                table: "platform_admins");

            migrationBuilder.DropColumn(
                name: "totp_secret",
                schema: "platform",
                table: "platform_admins");
        }
    }
}
