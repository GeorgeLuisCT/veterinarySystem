using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetSaas.Shared.Infrastructure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class PlatformAuditAppendOnly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // La auditoría del panel de plataforma también es solo de anexado (ADR 0003 §7).
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION platform.audit_logs_append_only() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'platform_audit_logs es solo de anexado: % no está permitido', TG_OP USING ERRCODE = 'insufficient_privilege';
                END $$;
                CREATE TRIGGER platform_audit_logs_no_update_delete BEFORE UPDATE OR DELETE ON platform.platform_audit_logs
                    FOR EACH ROW EXECUTE FUNCTION platform.audit_logs_append_only();
                CREATE TRIGGER platform_audit_logs_no_truncate BEFORE TRUNCATE ON platform.platform_audit_logs
                    FOR EACH STATEMENT EXECUTE FUNCTION platform.audit_logs_append_only();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS platform_audit_logs_no_update_delete ON platform.platform_audit_logs;
                DROP TRIGGER IF EXISTS platform_audit_logs_no_truncate ON platform.platform_audit_logs;
                DROP FUNCTION IF EXISTS platform.audit_logs_append_only();
                """);
        }
    }
}
