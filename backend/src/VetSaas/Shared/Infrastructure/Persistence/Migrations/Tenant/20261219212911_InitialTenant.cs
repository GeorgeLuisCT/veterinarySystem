using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetSaas.Shared.Infrastructure.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class InitialTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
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

            migrationBuilder.CreateTable(
                name: "catalog_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    catalog = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    plural_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    abbreviation = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_catalog_items", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "category_product",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_category_product", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "clinical_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    clinical_service_category = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    reminder_period = table.Column<int>(type: "integer", nullable: true),
                    reminder_period_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    required_sample_types = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_services", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "companies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    industry = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_companies", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "document_type",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    abbreviation = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_type", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "employees",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    first_name = table.Column<string>(type: "text", nullable: false),
                    last_name = table.Column<string>(type: "text", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    burden = table.Column<string>(type: "text", nullable: false),
                    calendar_color_hex = table.Column<string>(type: "text", nullable: true),
                    is_field_vet = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_employees", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "geo_zones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gps_coordinates = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_geo_zones", x => x.id);
                    table.ForeignKey(
                        name: "fk_geo_zones_geo_zones_parent_id",
                        column: x => x.parent_id,
                        principalTable: "geo_zones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "health_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_health_plans", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "laboratory_tests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    price = table.Column<decimal>(type: "numeric(10,2)", precision: 19, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratory_tests", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "preference_values",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_preference_values", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "prescription_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prescription_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    is_system = table.Column<bool>(type: "boolean", nullable: false),
                    permissions = table.Column<List<string>>(type: "text[]", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "suppliers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ruc = table.Column<string>(type: "text", nullable: true),
                    address = table.Column<string>(type: "text", nullable: true),
                    website = table.Column<string>(type: "text", nullable: true),
                    phone = table.Column<string>(type: "text", nullable: true),
                    email = table.Column<string>(type: "text", nullable: true),
                    supplier_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    bank_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    bank_account_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_suppliers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "treasury_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_treasury_accounts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    min_stock = table.Column<int>(type: "integer", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sku = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    presentation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    unit_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    content_total = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_products", x => x.id);
                    table.ForeignKey(
                        name: "fk_products_category_product_category_id",
                        column: x => x.category_id,
                        principalTable: "category_product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    location = table.Column<string>(type: "text", nullable: false),
                    time_zone = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    company_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_branches", x => x.id);
                    table.ForeignKey(
                        name: "fk_branches_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    email = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    address = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    document_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_number = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customer", x => x.id);
                    table.ForeignKey(
                        name: "fk_customer_document_type_document_type_id",
                        column: x => x.document_type_id,
                        principalTable: "document_type",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    password = table.Column<string>(type: "text", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    password_changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.ForeignKey(
                        name: "fk_users_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "health_plan_service_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    health_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_health_plan_service_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_health_plan_service_items_clinical_services_clinical_servic",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_health_plan_service_items_health_plans_health_plan_id",
                        column: x => x.health_plan_id,
                        principalTable: "health_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "laboratory_test_parameters",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    value_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    allowed_options = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    ref_min = table.Column<double>(type: "double precision", nullable: true),
                    ref_max = table.Column<double>(type: "double precision", nullable: true),
                    ref_text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    species = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    sex = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    age_min_months = table.Column<int>(type: "integer", nullable: true),
                    age_max_months = table.Column<int>(type: "integer", nullable: true),
                    decimals = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratory_test_parameters", x => x.id);
                    table.ForeignKey(
                        name: "fk_laboratory_test_parameters_laboratory_tests_test_id",
                        column: x => x.test_id,
                        principalTable: "laboratory_tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "accounts_payable",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    issue_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    amount_paid = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounts_payable", x => x.id);
                    table.ForeignKey(
                        name: "fk_accounts_payable_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "treasury_account_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    treasury_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    movement_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    movement_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_treasury_account_movements", x => x.id);
                    table.ForeignKey(
                        name: "fk_treasury_account_movements_treasury_accounts_treasury_accou",
                        column: x => x.treasury_account_id,
                        principalTable: "treasury_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "clinical_service_required_products",
                columns: table => new
                {
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    required_products_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_service_required_products", x => new { x.clinical_service_id, x.required_products_id });
                    table.ForeignKey(
                        name: "fk_clinical_service_required_products_clinical_services_clinic",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_clinical_service_required_products_products_required_produc",
                        column: x => x.required_products_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "prescription_template_medications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prescription_template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    custom_medication_name = table.Column<string>(type: "text", nullable: true),
                    dosage_amount = table.Column<decimal>(type: "numeric(12,3)", precision: 19, scale: 2, nullable: false),
                    dosage_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    frequency_value = table.Column<int>(type: "integer", nullable: false),
                    frequency_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    duration_value = table.Column<int>(type: "integer", nullable: false),
                    duration_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    instructions = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prescription_template_medications", x => x.id);
                    table.ForeignKey(
                        name: "fk_prescription_template_medications_prescription_templates_pr",
                        column: x => x.prescription_template_id,
                        principalTable: "prescription_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_prescription_template_medications_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "product_administration_routes",
                columns: table => new
                {
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    route = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_administration_routes", x => new { x.product_id, x.route });
                    table.ForeignKey(
                        name: "fk_product_administration_routes_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_batch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_number = table.Column<string>(type: "text", nullable: false),
                    expiration_date = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_batch", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_batch_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "product_sale_mode",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    quantity_equivalent = table.Column<double>(type: "double precision", nullable: false),
                    price = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    is_base_mode = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_sale_mode", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_sale_mode_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "branch_clinical_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_branch_clinical_services", x => x.id);
                    table.ForeignKey(
                        name: "fk_branch_clinical_services_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_branch_clinical_services_clinical_services_clinical_service",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    size = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    is_occupied = table.Column<bool>(type: "boolean", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cages", x => x.id);
                    table.ForeignKey(
                        name: "fk_cages_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_branch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_employee_branch", x => x.id);
                    table.ForeignKey(
                        name: "fk_employee_branch_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_employee_branch_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventory_movement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inventory_movement", x => x.id);
                    table.ForeignKey(
                        name: "fk_inventory_movement_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inventory_movement_branches_target_branch_id",
                        column: x => x.target_branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inventory_movement_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inventory_movement_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "laboratories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contact_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    contact_phone = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    contact_email = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratories", x => x.id);
                    table.ForeignKey(
                        name: "fk_laboratories_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operating_rooms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_operating_rooms", x => x.id);
                    table.ForeignKey(
                        name: "fk_operating_rooms_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_branch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_branch", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_branch_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_branch_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "vehicles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    license_plate = table.Column<string>(type: "text", nullable: true),
                    assigned_vet_employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    home_branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicles", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicles_branches_home_branch_id",
                        column: x => x.home_branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicles_employees_assigned_vet_employee_id",
                        column: x => x.assigned_vet_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "animal",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    photo_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    species = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    breed = table.Column<string>(type: "text", nullable: true),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: false),
                    sex = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    microchip_number = table.Column<string>(type: "text", nullable: true),
                    allergies = table.Column<List<string>>(type: "text[]", nullable: false),
                    chronic_conditions = table.Column<List<string>>(type: "text[]", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_animal", x => x.id);
                    table.ForeignKey(
                        name: "fk_animal_customer_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "farms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    zone_id = table.Column<Guid>(type: "uuid", nullable: true),
                    location_description = table.Column<string>(type: "text", nullable: true),
                    gps_coordinates = table.Column<string>(type: "text", nullable: true),
                    address_label = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_farms", x => x.id);
                    table.ForeignKey(
                        name: "fk_farms_customer_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_farms_geo_zones_zone_id",
                        column: x => x.zone_id,
                        principalTable: "geo_zones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cash_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cashier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    opened_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    opening_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    calculated_closing_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: true),
                    counted_closing_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: true),
                    difference_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: true),
                    closing_notes = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cash_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_cash_sessions_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_sessions_users_cashier_id",
                        column: x => x.cashier_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "password_reset_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    invalidated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    requested_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_password_reset_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_password_reset_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_reason = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    created_by_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sales",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    document_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    document_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    subtotal = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    tax_total = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    grand_total = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    source_attention_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sales", x => x.id);
                    table.ForeignKey(
                        name: "fk_sales_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sales_customer_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sales_users_seller_id",
                        column: x => x.seller_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    roles_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.roles_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_user_roles_roles_roles_id",
                        column: x => x.roles_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "account_payable_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_payable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    treasury_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    payment_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_payable_payments", x => x.id);
                    table.ForeignKey(
                        name: "fk_account_payable_payments_accounts_payable_account_payable_id",
                        column: x => x.account_payable_id,
                        principalTable: "accounts_payable",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_account_payable_payments_treasury_accounts_treasury_account",
                        column: x => x.treasury_account_id,
                        principalTable: "treasury_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kardex_movement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    resulting_stock = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    origin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    origin_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kardex_movement", x => x.id);
                    table.ForeignKey(
                        name: "fk_kardex_movement_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kardex_movement_product_batch_batch_id",
                        column: x => x.batch_id,
                        principalTable: "product_batch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kardex_movement_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_movement_product",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    movement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    quantity = table.Column<double>(type: "double precision", nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    product_batch_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inventory_movement_product", x => x.id);
                    table.ForeignKey(
                        name: "fk_inventory_movement_product_inventory_movement_movement_id",
                        column: x => x.movement_id,
                        principalTable: "inventory_movement",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_inventory_movement_product_product_batch_product_batch_id",
                        column: x => x.product_batch_id,
                        principalTable: "product_batch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inventory_movement_product_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "laboratory_test_laboratories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    laboratory_test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    laboratory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratory_test_laboratories", x => x.id);
                    table.ForeignKey(
                        name: "fk_laboratory_test_laboratories_laboratories_laboratory_id",
                        column: x => x.laboratory_id,
                        principalTable: "laboratories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_laboratory_test_laboratories_laboratory_tests_laboratory_te",
                        column: x => x.laboratory_test_id,
                        principalTable: "laboratory_tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "field_route_day",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: true),
                    route_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_route_day", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_route_day_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_route_day_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "product_vehicle_stock",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_vehicle_stock", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_vehicle_stock_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_vehicle_stock_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_location_ping",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    latitude = table.Column<double>(type: "double precision", nullable: false),
                    longitude = table.Column<double>(type: "double precision", nullable: false),
                    speed_kmh = table.Column<double>(type: "double precision", nullable: true),
                    note = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_location_ping", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_location_ping_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_location_ping_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "appointments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    start_date_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    estimated_duration_minutes = table.Column<int>(type: "integer", nullable: true),
                    type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    requester_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    requester_email = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    requester_phone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    request_notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_appointments", x => x.id);
                    table.ForeignKey(
                        name: "fk_appointments_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appointments_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appointments_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "medical_record_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    category = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    visibility = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_medical_record_entries", x => x.id);
                    table.ForeignKey(
                        name: "fk_medical_record_entries_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medical_record_entries_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medical_record_entries_clinical_services_clinical_service_id",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medical_record_entries_employees_created_by_employee_id",
                        column: x => x.created_by_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reminders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reminder_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reminders", x => x.id);
                    table.ForeignKey(
                        name: "fk_reminders_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_visits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    farm_id = table.Column<Guid>(type: "uuid", nullable: true),
                    zone_id = table.Column<Guid>(type: "uuid", nullable: true),
                    field_vet_employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: true),
                    scheduled_date_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    start_date_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    end_date_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    objective = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    route_order = table.Column<int>(type: "integer", nullable: true),
                    report_summary = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visits", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visits_employees_field_vet_employee_id",
                        column: x => x.field_vet_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visits_farms_farm_id",
                        column: x => x.farm_id,
                        principalTable: "farms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visits_geo_zones_zone_id",
                        column: x => x.zone_id,
                        principalTable: "geo_zones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visits_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cash_session_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    movement_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    reason = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    registered_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    registered_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cash_session_movements", x => x.id);
                    table.ForeignKey(
                        name: "fk_cash_session_movements_cash_sessions_cash_session_id",
                        column: x => x.cash_session_id,
                        principalTable: "cash_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_cash_session_movements_users_registered_by_id",
                        column: x => x.registered_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_details",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(14,3)", precision: 19, scale: 2, nullable: false),
                    line_subtotal = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    tax_rate = table.Column<decimal>(type: "numeric(6,4)", precision: 19, scale: 2, nullable: true),
                    tax_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: true),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sale_mode_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_batch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unit_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    service_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    service_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    metadata_json = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sale_details", x => x.id);
                    table.ForeignKey(
                        name: "fk_sale_details_product_batch_product_batch_id",
                        column: x => x.product_batch_id,
                        principalTable: "product_batch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_details_product_sale_mode_sale_mode_id",
                        column: x => x.sale_mode_id,
                        principalTable: "product_sale_mode",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_details_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_details_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount_paid = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    payment_method = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    paid_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    payment_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    cash_session_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sale_payments", x => x.id);
                    table.ForeignKey(
                        name: "fk_sale_payments_cash_sessions_cash_session_id",
                        column: x => x.cash_session_id,
                        principalTable: "cash_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_payments_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "clinical_appointment_details",
                columns: table => new
                {
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    veterinarian_id = table.Column<Guid>(type: "uuid", nullable: false),
                    consultation_reason = table.Column<string>(type: "text", nullable: true),
                    clinical_notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_appointment_details", x => x.appointment_id);
                    table.ForeignKey(
                        name: "fk_clinical_appointment_details_appointments_appointment_id",
                        column: x => x.appointment_id,
                        principalTable: "appointments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_clinical_appointment_details_clinical_services_clinical_ser",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_clinical_appointment_details_employees_veterinarian_id",
                        column: x => x.veterinarian_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "grooming_appointment_details",
                columns: table => new
                {
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stylist_id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_special_notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_grooming_appointment_details", x => x.appointment_id);
                    table.ForeignKey(
                        name: "fk_grooming_appointment_details_appointments_appointment_id",
                        column: x => x.appointment_id,
                        principalTable: "appointments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_grooming_appointment_details_clinical_services_clinical_ser",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_grooming_appointment_details_employees_stylist_id",
                        column: x => x.stylist_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_route_stop",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    route_day_id = table.Column<Guid>(type: "uuid", nullable: false),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    eta = table.Column<TimeOnly>(type: "time without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_route_stop", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_route_stop_field_route_day_route_day_id",
                        column: x => x.route_day_id,
                        principalTable: "field_route_day",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_field_route_stop_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    farm_id = table.Column<Guid>(type: "uuid", nullable: false),
                    zone_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    priority = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    assigned_to = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    due_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_field_visit_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_tasks", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_tasks_employees_assigned_to",
                        column: x => x.assigned_to,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_tasks_employees_created_by",
                        column: x => x.created_by,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_tasks_farms_farm_id",
                        column: x => x.farm_id,
                        principalTable: "farms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_tasks_field_visits_created_field_visit_id",
                        column: x => x.created_field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_tasks_geo_zones_zone_id",
                        column: x => x.zone_id,
                        principalTable: "geo_zones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_team_status",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    current_visit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    location_text = table.Column<string>(type: "text", nullable: true),
                    gps_coordinates = table.Column<string>(type: "text", nullable: true),
                    last_ping_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_team_status", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_team_status_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_team_status_field_visits_current_visit_id",
                        column: x => x.current_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_attachments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_name = table.Column<string>(type: "text", nullable: false),
                    file_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    mime_type = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_attachments", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_attachments_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_biosecurity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_and_equipment_cleaned = table.Column<bool>(type: "boolean", nullable: false),
                    ppe_used = table.Column<bool>(type: "boolean", nullable: false),
                    hand_hygiene = table.Column<bool>(type: "boolean", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_biosecurity", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_biosecurity_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_companions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_companions", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_companions_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visit_companions_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_product_usage",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    quantity_used = table.Column<int>(type: "integer", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: true),
                    subtotal = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_product_usage", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_product_usage_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_field_visit_product_usage_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visit_product_usage_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_report",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    findings = table.Column<string>(type: "text", nullable: true),
                    diagnoses = table.Column<string>(type: "text", nullable: true),
                    recommendations = table.Column<string>(type: "text", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_report", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_report_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_service_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: false),
                    performed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_service_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_service_items_clinical_services_clinical_servic",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visit_service_items_employees_performed_by",
                        column: x => x.performed_by,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visit_service_items_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_stock_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    movement_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity_delta = table.Column<int>(type: "integer", nullable: false),
                    from_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    to_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    field_visit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_stock_movements", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_stock_movements_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_stock_movements_employees_created_by",
                        column: x => x.created_by,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_stock_movements_field_visits_field_visit_id",
                        column: x => x.field_visit_id,
                        principalTable: "field_visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_stock_movements_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_stock_movements_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_service_animals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_service_animals", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_service_animals_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_field_visit_service_animals_field_visit_service_items_servi",
                        column: x => x.service_item_id,
                        principalTable: "field_visit_service_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_service_groups",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    species = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    breed = table.Column<string>(type: "text", nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_service_groups", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_service_groups_field_visit_service_items_servic",
                        column: x => x.service_item_id,
                        principalTable: "field_visit_service_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "field_visit_service_products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dose = table.Column<decimal>(type: "numeric(12,3)", precision: 19, scale: 2, nullable: true),
                    unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    administration_route = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_visit_service_products", x => x.id);
                    table.ForeignKey(
                        name: "fk_field_visit_service_products_field_visit_service_items_serv",
                        column: x => x.service_item_id,
                        principalTable: "field_visit_service_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_field_visit_service_products_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "anesthetic_drugs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgical_report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phase = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    dose_amount = table.Column<decimal>(type: "numeric(10,4)", precision: 19, scale: 2, nullable: false),
                    dose_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    route = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_anesthetic_drugs", x => x.id);
                    table.ForeignKey(
                        name: "fk_anesthetic_drugs_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "attentions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attending_employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgical_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    check_in_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    is_emergency = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_attentions", x => x.id);
                    table.ForeignKey(
                        name: "fk_attentions_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_attentions_appointments_appointment_id",
                        column: x => x.appointment_id,
                        principalTable: "appointments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_attentions_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_attentions_clinical_services_clinical_service_id",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_attentions_employees_attending_employee_id",
                        column: x => x.attending_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "clinical_attention",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    attention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visit_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    subjective = table.Column<string>(type: "text", nullable: true),
                    objective = table.Column<string>(type: "text", nullable: true),
                    assessment = table.Column<string>(type: "text", nullable: true),
                    plan = table.Column<string>(type: "text", nullable: true),
                    weight_kg = table.Column<double>(type: "double precision", nullable: true),
                    temperature_celsius = table.Column<double>(type: "double precision", nullable: true),
                    heart_rate = table.Column<int>(type: "integer", nullable: true),
                    respiratory_rate = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_attention", x => x.id);
                    table.ForeignKey(
                        name: "fk_clinical_attention_attentions_attention_id",
                        column: x => x.attention_id,
                        principalTable: "attentions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "grooming_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    attention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    finished_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    assigned_professional_id = table.Column<Guid>(type: "uuid", nullable: true),
                    charged_price = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: true),
                    sale_detail_id = table.Column<Guid>(type: "uuid", nullable: true),
                    behavior_notes = table.Column<string>(type: "text", nullable: true),
                    clinical_observations = table.Column<string>(type: "text", nullable: true),
                    photo_urls = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_grooming_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_grooming_sessions_attentions_attention_id",
                        column: x => x.attention_id,
                        principalTable: "attentions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_grooming_sessions_employees_assigned_professional_id",
                        column: x => x.assigned_professional_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hospitalizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cage_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attention_id = table.Column<Guid>(type: "uuid", nullable: true),
                    admission_timing = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    cause = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: true),
                    admission_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    discharge_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    admission_notes = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hospitalizations", x => x.id);
                    table.ForeignKey(
                        name: "fk_hospitalizations_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hospitalizations_attentions_attention_id",
                        column: x => x.attention_id,
                        principalTable: "attentions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hospitalizations_cages_cage_id",
                        column: x => x.cage_id,
                        principalTable: "cages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hospitalizations_clinical_services_clinical_service_id",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "surgical_reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    attention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    surgery_start_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    surgery_end_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    surgeon_id = table.Column<Guid>(type: "uuid", nullable: true),
                    anesthesiologist_id = table.Column<Guid>(type: "uuid", nullable: true),
                    operating_room_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assistant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    monitoring = table.Column<string>(type: "text", nullable: true),
                    findings = table.Column<string>(type: "text", nullable: true),
                    surgical_technique_description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_surgical_reports", x => x.id);
                    table.ForeignKey(
                        name: "fk_surgical_reports_attentions_attention_id",
                        column: x => x.attention_id,
                        principalTable: "attentions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_reports_employees_anesthesiologist_id",
                        column: x => x.anesthesiologist_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_reports_employees_assistant_id",
                        column: x => x.assistant_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_reports_employees_surgeon_id",
                        column: x => x.surgeon_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_reports_operating_rooms_operating_room_id",
                        column: x => x.operating_room_id,
                        principalTable: "operating_rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "clinical_service_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_attention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    sale_detail_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_service_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_clinical_service_items_clinical_attention_clinical_attentio",
                        column: x => x.clinical_attention_id,
                        principalTable: "clinical_attention",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_clinical_service_items_clinical_services_clinical_service_id",
                        column: x => x.clinical_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "laboratory_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_attention_id = table.Column<Guid>(type: "uuid", nullable: true),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requesting_employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    laboratory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    clinical_notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratory_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_laboratory_requests_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_laboratory_requests_clinical_attention_clinical_attention_id",
                        column: x => x.clinical_attention_id,
                        principalTable: "clinical_attention",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_laboratory_requests_employees_requesting_employee_id",
                        column: x => x.requesting_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_laboratory_requests_laboratories_laboratory_id",
                        column: x => x.laboratory_id,
                        principalTable: "laboratories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "medication_administrations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    administered_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    dose_amount = table.Column<decimal>(type: "numeric(10,2)", precision: 19, scale: 2, nullable: true),
                    dose_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    route = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    frequency_value = table.Column<int>(type: "integer", nullable: true),
                    frequency_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    administered_by_employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    clinical_attention_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_medication_administrations", x => x.id);
                    table.ForeignKey(
                        name: "fk_medication_administrations_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medication_administrations_clinical_attention_clinical_atte",
                        column: x => x.clinical_attention_id,
                        principalTable: "clinical_attention",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_medication_administrations_employees_administered_by_employ",
                        column: x => x.administered_by_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medication_administrations_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "surgical_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    animal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recommended_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    clinical_attention_id = table.Column<Guid>(type: "uuid", nullable: true),
                    operating_room_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_surgical_orders", x => x.id);
                    table.ForeignKey(
                        name: "fk_surgical_orders_animal_animal_id",
                        column: x => x.animal_id,
                        principalTable: "animal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_orders_clinical_attention_clinical_attention_id",
                        column: x => x.clinical_attention_id,
                        principalTable: "clinical_attention",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_surgical_orders_clinical_services_recommended_service_id",
                        column: x => x.recommended_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_orders_employees_requested_by_id",
                        column: x => x.requested_by_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_orders_operating_rooms_operating_room_id",
                        column: x => x.operating_room_id,
                        principalTable: "operating_rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "grooming_materials_used",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    grooming_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unregistered_product_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 19, scale: 2, nullable: false),
                    unit_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: true),
                    subtotal = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_grooming_materials_used", x => x.id);
                    table.ForeignKey(
                        name: "fk_grooming_materials_used_grooming_sessions_grooming_session_",
                        column: x => x.grooming_session_id,
                        principalTable: "grooming_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_grooming_materials_used_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "evolution_notes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    hospitalization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_evolution_notes", x => x.id);
                    table.ForeignKey(
                        name: "fk_evolution_notes_employees_author_employee_id",
                        column: x => x.author_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_evolution_notes_hospitalizations_hospitalization_id",
                        column: x => x.hospitalization_id,
                        principalTable: "hospitalizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "hospitalization_vital_signs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    hospitalization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recorded_by_employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    weight_kg = table.Column<double>(type: "double precision", nullable: true),
                    temperature_celsius = table.Column<double>(type: "double precision", nullable: true),
                    heart_rate = table.Column<int>(type: "integer", nullable: true),
                    respiratory_rate = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hospitalization_vital_signs", x => x.id);
                    table.ForeignKey(
                        name: "fk_hospitalization_vital_signs_employees_recorded_by_employee_",
                        column: x => x.recorded_by_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hospitalization_vital_signs_hospitalizations_hospitalizatio",
                        column: x => x.hospitalization_id,
                        principalTable: "hospitalizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "treatment_schedules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    hospitalization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    treatment_name = table.Column<string>(type: "text", nullable: false),
                    scheduled_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_completed = table.Column<bool>(type: "boolean", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completed_by_employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_treatment_schedules", x => x.id);
                    table.ForeignKey(
                        name: "fk_treatment_schedules_employees_completed_by_employee_id",
                        column: x => x.completed_by_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_treatment_schedules_hospitalizations_hospitalization_id",
                        column: x => x.hospitalization_id,
                        principalTable: "hospitalizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "post_operative_indications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgical_report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    non_drug_instruction = table.Column<string>(type: "text", nullable: true),
                    dose_amount = table.Column<decimal>(type: "numeric(10,4)", precision: 19, scale: 2, nullable: true),
                    dose_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    frequency_value = table.Column<int>(type: "integer", nullable: true),
                    frequency_unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    route = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_post_operative_indications", x => x.id);
                    table.ForeignKey(
                        name: "fk_post_operative_indications_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_post_operative_indications_surgical_reports_surgical_report",
                        column: x => x.surgical_report_id,
                        principalTable: "surgical_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "surgical_materials",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgical_report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unregistered_product_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_surgical_materials", x => x.id);
                    table.ForeignKey(
                        name: "fk_surgical_materials_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_materials_surgical_reports_surgical_report_id",
                        column: x => x.surgical_report_id,
                        principalTable: "surgical_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "clinical_service_product",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinical_service_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    dose = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    administration_route = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinical_service_product", x => x.id);
                    table.ForeignKey(
                        name: "fk_clinical_service_product_clinical_service_items_clinical_se",
                        column: x => x.clinical_service_item_id,
                        principalTable: "clinical_service_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_clinical_service_product_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "laboratory_request_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    laboratory_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    processed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reported_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    verified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 19, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(14,2)", precision: 19, scale: 2, nullable: false),
                    sale_detail_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratory_request_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_laboratory_request_items_laboratory_requests_laboratory_req",
                        column: x => x.laboratory_request_id,
                        principalTable: "laboratory_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_laboratory_request_items_laboratory_tests_test_id",
                        column: x => x.test_id,
                        principalTable: "laboratory_tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "surgical_appointment_details",
                columns: table => new
                {
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    final_service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgeon_id = table.Column<Guid>(type: "uuid", nullable: false),
                    anesthetist_id = table.Column<Guid>(type: "uuid", nullable: true),
                    operating_room_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prep_instructions = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_surgical_appointment_details", x => x.appointment_id);
                    table.ForeignKey(
                        name: "fk_surgical_appointment_details_appointments_appointment_id",
                        column: x => x.appointment_id,
                        principalTable: "appointments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_surgical_appointment_details_clinical_services_final_servic",
                        column: x => x.final_service_id,
                        principalTable: "clinical_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_appointment_details_employees_anesthetist_id",
                        column: x => x.anesthetist_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_appointment_details_employees_surgeon_id",
                        column: x => x.surgeon_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_appointment_details_operating_rooms_operating_room",
                        column: x => x.operating_room_id,
                        principalTable: "operating_rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgical_appointment_details_surgical_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "surgical_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "treatment_schedule_products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    treatment_schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 2, nullable: false),
                    unit = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_treatment_schedule_products", x => x.id);
                    table.ForeignKey(
                        name: "fk_treatment_schedule_products_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_treatment_schedule_products_treatment_schedules_treatment_s",
                        column: x => x.treatment_schedule_id,
                        principalTable: "treatment_schedules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "laboratory_result_values",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parameter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numeric_value = table.Column<double>(type: "double precision", nullable: true),
                    text_value = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    boolean_value = table.Column<bool>(type: "boolean", nullable: true),
                    unit_override = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    out_of_range = table.Column<bool>(type: "boolean", nullable: true),
                    flag = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    comment = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratory_result_values", x => x.id);
                    table.ForeignKey(
                        name: "fk_laboratory_result_values_laboratory_request_items_request_i",
                        column: x => x.request_item_id,
                        principalTable: "laboratory_request_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_laboratory_result_values_laboratory_test_parameters_paramet",
                        column: x => x.parameter_id,
                        principalTable: "laboratory_test_parameters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_account_payable_payments_account_payable_id",
                table: "account_payable_payments",
                column: "account_payable_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_payable_payments_treasury_account_id",
                table: "account_payable_payments",
                column: "treasury_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_accounts_payable_supplier_id",
                table: "accounts_payable",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_anesthetic_drugs_product_id",
                table: "anesthetic_drugs",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_anesthetic_drugs_surgical_report_id",
                table: "anesthetic_drugs",
                column: "surgical_report_id");

            migrationBuilder.CreateIndex(
                name: "ix_animal_customer_id",
                table: "animal",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_animal_microchip_number",
                table: "animal",
                column: "microchip_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_appointments_animal_id",
                table: "appointments",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_appointments_branch_id_start_date_time",
                table: "appointments",
                columns: new[] { "branch_id", "start_date_time" });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_employee_id",
                table: "appointments",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_attentions_animal_id",
                table: "attentions",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_attentions_attending_employee_id",
                table: "attentions",
                column: "attending_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_attentions_branch_id_status",
                table: "attentions",
                columns: new[] { "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_attentions_clinical_service_id",
                table: "attentions",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_attentions_surgical_order_id",
                table: "attentions",
                column: "surgical_order_id");

            migrationBuilder.CreateIndex(
                name: "uq_attentions_appointment",
                table: "attentions",
                column: "appointment_id",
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

            migrationBuilder.CreateIndex(
                name: "ix_branch_clinical_services_clinical_service_id",
                table: "branch_clinical_services",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "uk_branch_service",
                table: "branch_clinical_services",
                columns: new[] { "branch_id", "clinical_service_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_branches_company_id",
                table: "branches",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "ix_branches_name",
                table: "branches",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cages_branch_id",
                table: "cages",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_cages_name",
                table: "cages",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cash_session_movements_cash_session_id",
                table: "cash_session_movements",
                column: "cash_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_session_movements_registered_by_id",
                table: "cash_session_movements",
                column: "registered_by_id");

            migrationBuilder.CreateIndex(
                name: "idx_cash_session_branch_status",
                table: "cash_sessions",
                columns: new[] { "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "idx_cash_session_cashier",
                table: "cash_sessions",
                column: "cashier_id");

            migrationBuilder.CreateIndex(
                name: "ux_cash_session_one_open_per_branch",
                table: "cash_sessions",
                column: "branch_id",
                unique: true,
                filter: "status = 'OPEN'");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_items_catalog_code",
                table: "catalog_items",
                columns: new[] { "catalog", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_category_product_name",
                table: "category_product",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clinical_appointment_details_clinical_service_id",
                table: "clinical_appointment_details",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_appointment_details_veterinarian_id",
                table: "clinical_appointment_details",
                column: "veterinarian_id");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_attention_attention_id",
                table: "clinical_attention",
                column: "attention_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clinical_service_items_clinical_attention_id",
                table: "clinical_service_items",
                column: "clinical_attention_id");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_service_items_clinical_service_id",
                table: "clinical_service_items",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_service_product_clinical_service_item_id",
                table: "clinical_service_product",
                column: "clinical_service_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_service_product_product_id",
                table: "clinical_service_product",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_service_required_products_required_products_id",
                table: "clinical_service_required_products",
                column: "required_products_id");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_services_name",
                table: "clinical_services",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_companies_name",
                table: "companies",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_document_number",
                table: "customer",
                column: "document_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_document_type_id",
                table: "customer",
                column: "document_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_customer_email",
                table: "customer",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_phone_number",
                table: "customer",
                column: "phone_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_document_type_name",
                table: "document_type",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_employee_branch_branch_id",
                table: "employee_branch",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_branch_employee_id",
                table: "employee_branch",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_employees_email",
                table: "employees",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_evolution_notes_author_employee_id",
                table: "evolution_notes",
                column: "author_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_evolution_notes_hospitalization_id",
                table: "evolution_notes",
                column: "hospitalization_id");

            migrationBuilder.CreateIndex(
                name: "ix_farms_customer_id",
                table: "farms",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_farms_zone_id",
                table: "farms",
                column: "zone_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_route_day_employee_id_route_date",
                table: "field_route_day",
                columns: new[] { "employee_id", "route_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_route_day_vehicle_id",
                table: "field_route_day",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_route_stop_field_visit_id",
                table: "field_route_stop",
                column: "field_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_route_stop_route_day_id",
                table: "field_route_stop",
                column: "route_day_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_tasks_assigned_to",
                table: "field_tasks",
                column: "assigned_to");

            migrationBuilder.CreateIndex(
                name: "ix_field_tasks_created_by",
                table: "field_tasks",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_field_tasks_created_field_visit_id",
                table: "field_tasks",
                column: "created_field_visit_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_tasks_farm_id",
                table: "field_tasks",
                column: "farm_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_tasks_priority",
                table: "field_tasks",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "ix_field_tasks_status",
                table: "field_tasks",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_field_tasks_zone_id",
                table: "field_tasks",
                column: "zone_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_team_status_current_visit_id",
                table: "field_team_status",
                column: "current_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_team_status_employee_id",
                table: "field_team_status",
                column: "employee_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_attachments_field_visit_id",
                table: "field_visit_attachments",
                column: "field_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_biosecurity_field_visit_id",
                table: "field_visit_biosecurity",
                column: "field_visit_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_companions_employee_id",
                table: "field_visit_companions",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_companions_field_visit_id_employee_id",
                table: "field_visit_companions",
                columns: new[] { "field_visit_id", "employee_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_product_usage_field_visit_id",
                table: "field_visit_product_usage",
                column: "field_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_product_usage_product_id",
                table: "field_visit_product_usage",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_product_usage_vehicle_id",
                table: "field_visit_product_usage",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_report_field_visit_id",
                table: "field_visit_report",
                column: "field_visit_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_animals_animal_id",
                table: "field_visit_service_animals",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_animals_service_item_id",
                table: "field_visit_service_animals",
                column: "service_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_groups_service_item_id",
                table: "field_visit_service_groups",
                column: "service_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_items_clinical_service_id",
                table: "field_visit_service_items",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_items_field_visit_id",
                table: "field_visit_service_items",
                column: "field_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_items_performed_by",
                table: "field_visit_service_items",
                column: "performed_by");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_products_product_id",
                table: "field_visit_service_products",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visit_service_products_service_item_id",
                table: "field_visit_service_products",
                column: "service_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_farm_id",
                table: "field_visits",
                column: "farm_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_field_vet_employee_id",
                table: "field_visits",
                column: "field_vet_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_scheduled_date_time",
                table: "field_visits",
                column: "scheduled_date_time");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_status",
                table: "field_visits",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_vehicle_id",
                table: "field_visits",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_zone_id",
                table: "field_visits",
                column: "zone_id");

            migrationBuilder.CreateIndex(
                name: "ix_geo_zones_name_parent_id",
                table: "geo_zones",
                columns: new[] { "name", "parent_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_geo_zones_parent_id",
                table: "geo_zones",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_grooming_appointment_details_clinical_service_id",
                table: "grooming_appointment_details",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_grooming_appointment_details_stylist_id",
                table: "grooming_appointment_details",
                column: "stylist_id");

            migrationBuilder.CreateIndex(
                name: "ix_grooming_materials_used_grooming_session_id",
                table: "grooming_materials_used",
                column: "grooming_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_grooming_materials_used_product_id",
                table: "grooming_materials_used",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "idx_grooming_status_start",
                table: "grooming_sessions",
                columns: new[] { "status", "started_at" });

            migrationBuilder.CreateIndex(
                name: "ix_grooming_sessions_assigned_professional_id",
                table: "grooming_sessions",
                column: "assigned_professional_id");

            migrationBuilder.CreateIndex(
                name: "ix_grooming_sessions_attention_id",
                table: "grooming_sessions",
                column: "attention_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_health_plan_service_items_clinical_service_id",
                table: "health_plan_service_items",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_health_plan_service_items_health_plan_id",
                table: "health_plan_service_items",
                column: "health_plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_health_plans_name",
                table: "health_plans",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hospitalization_vital_signs_hospitalization_id",
                table: "hospitalization_vital_signs",
                column: "hospitalization_id");

            migrationBuilder.CreateIndex(
                name: "ix_hospitalization_vital_signs_recorded_by_employee_id",
                table: "hospitalization_vital_signs",
                column: "recorded_by_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_hospitalizations_animal_id",
                table: "hospitalizations",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_hospitalizations_attention_id",
                table: "hospitalizations",
                column: "attention_id");

            migrationBuilder.CreateIndex(
                name: "ix_hospitalizations_cage_id",
                table: "hospitalizations",
                column: "cage_id");

            migrationBuilder.CreateIndex(
                name: "ix_hospitalizations_clinical_service_id",
                table: "hospitalizations",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_branch_id",
                table: "inventory_movement",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_date",
                table: "inventory_movement",
                column: "date");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_employee_id",
                table: "inventory_movement",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_supplier_id",
                table: "inventory_movement",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_target_branch_id",
                table: "inventory_movement",
                column: "target_branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_product_movement_id",
                table: "inventory_movement_product",
                column: "movement_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_product_product_batch_id",
                table: "inventory_movement_product",
                column: "product_batch_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movement_product_product_id",
                table: "inventory_movement_product",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_kardex_movement_batch_id",
                table: "kardex_movement",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "ix_kardex_movement_branch_id",
                table: "kardex_movement",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_kardex_movement_origin_type_origin_id",
                table: "kardex_movement",
                columns: new[] { "origin_type", "origin_id" });

            migrationBuilder.CreateIndex(
                name: "ix_kardex_movement_product_id_branch_id_batch_id",
                table: "kardex_movement",
                columns: new[] { "product_id", "branch_id", "batch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_laboratories_branch_id",
                table: "laboratories",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratories_name",
                table: "laboratories",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_request_items_laboratory_request_id",
                table: "laboratory_request_items",
                column: "laboratory_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_request_items_test_id",
                table: "laboratory_request_items",
                column: "test_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_requests_animal_id",
                table: "laboratory_requests",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_requests_clinical_attention_id",
                table: "laboratory_requests",
                column: "clinical_attention_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_requests_laboratory_id",
                table: "laboratory_requests",
                column: "laboratory_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_requests_requesting_employee_id",
                table: "laboratory_requests",
                column: "requesting_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_result_values_parameter_id",
                table: "laboratory_result_values",
                column: "parameter_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_result_values_request_item_id_parameter_id",
                table: "laboratory_result_values",
                columns: new[] { "request_item_id", "parameter_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_test_laboratories_laboratory_id",
                table: "laboratory_test_laboratories",
                column: "laboratory_id");

            migrationBuilder.CreateIndex(
                name: "uk_test_lab",
                table: "laboratory_test_laboratories",
                columns: new[] { "laboratory_test_id", "laboratory_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_test_parameters_test_id",
                table: "laboratory_test_parameters",
                column: "test_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratory_tests_code",
                table: "laboratory_tests",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_medical_record_entries_animal_id_occurred_at",
                table: "medical_record_entries",
                columns: new[] { "animal_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_medical_record_entries_branch_id",
                table: "medical_record_entries",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_medical_record_entries_clinical_service_id",
                table: "medical_record_entries",
                column: "clinical_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_medical_record_entries_created_by_employee_id",
                table: "medical_record_entries",
                column: "created_by_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_medication_administrations_administered_by_employee_id",
                table: "medication_administrations",
                column: "administered_by_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_medication_administrations_animal_id",
                table: "medication_administrations",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_medication_administrations_clinical_attention_id",
                table: "medication_administrations",
                column: "clinical_attention_id");

            migrationBuilder.CreateIndex(
                name: "ix_medication_administrations_product_id",
                table: "medication_administrations",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_operating_rooms_branch_id",
                table: "operating_rooms",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_token_hash",
                table: "password_reset_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_user_id",
                table: "password_reset_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_post_operative_indications_product_id",
                table: "post_operative_indications",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_post_operative_indications_surgical_report_id",
                table: "post_operative_indications",
                column: "surgical_report_id");

            migrationBuilder.CreateIndex(
                name: "ix_preference_values_owner_owner_id_key",
                table: "preference_values",
                columns: new[] { "owner", "owner_id", "key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_prescription_template_medications_prescription_template_id",
                table: "prescription_template_medications",
                column: "prescription_template_id");

            migrationBuilder.CreateIndex(
                name: "ix_prescription_template_medications_product_id",
                table: "prescription_template_medications",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_prescription_templates_name",
                table: "prescription_templates",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_batch_product_id_batch_number",
                table: "product_batch",
                columns: new[] { "product_id", "batch_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_branch_branch_id",
                table: "product_branch",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_branch_product_id_branch_id",
                table: "product_branch",
                columns: new[] { "product_id", "branch_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uk_product_base_mode",
                table: "product_sale_mode",
                columns: new[] { "product_id", "unit_type" },
                unique: true,
                filter: "is_base_mode IS TRUE");

            migrationBuilder.CreateIndex(
                name: "ix_product_stock_movements_branch_id",
                table: "product_stock_movements",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_stock_movements_created_at",
                table: "product_stock_movements",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_product_stock_movements_created_by",
                table: "product_stock_movements",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_product_stock_movements_field_visit_id",
                table: "product_stock_movements",
                column: "field_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_stock_movements_movement_type",
                table: "product_stock_movements",
                column: "movement_type");

            migrationBuilder.CreateIndex(
                name: "ix_product_stock_movements_product_id",
                table: "product_stock_movements",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_stock_movements_vehicle_id",
                table: "product_stock_movements",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_vehicle_stock_product_id",
                table: "product_vehicle_stock",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_vehicle_stock_vehicle_id_product_id",
                table: "product_vehicle_stock",
                columns: new[] { "vehicle_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_category_id",
                table: "products",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_products_sku",
                table: "products",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_family_id",
                table: "refresh_tokens",
                column: "family_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_token_hash",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_user_id",
                table: "refresh_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_reminders_animal_id",
                table: "reminders",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_roles_code",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_roles_name",
                table: "roles",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sale_details_product_batch_id",
                table: "sale_details",
                column: "product_batch_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_details_product_id",
                table: "sale_details",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_details_sale_id",
                table: "sale_details",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_details_sale_mode_id",
                table: "sale_details",
                column: "sale_mode_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_details_service_type_service_item_id",
                table: "sale_details",
                columns: new[] { "service_type", "service_item_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_payments_cash_session_id",
                table: "sale_payments",
                column: "cash_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_payments_sale_id",
                table: "sale_payments",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_branch_id_status",
                table: "sales",
                columns: new[] { "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_customer_id",
                table: "sales",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_document_type_document_number",
                table: "sales",
                columns: new[] { "document_type", "document_number" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_seller_id",
                table: "sales",
                column: "seller_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_appointment_details_anesthetist_id",
                table: "surgical_appointment_details",
                column: "anesthetist_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_appointment_details_final_service_id",
                table: "surgical_appointment_details",
                column: "final_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_appointment_details_operating_room_id",
                table: "surgical_appointment_details",
                column: "operating_room_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_appointment_details_surgeon_id",
                table: "surgical_appointment_details",
                column: "surgeon_id");

            migrationBuilder.CreateIndex(
                name: "uk_surgical_detail_order",
                table: "surgical_appointment_details",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_surgical_materials_product_id",
                table: "surgical_materials",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_materials_surgical_report_id",
                table: "surgical_materials",
                column: "surgical_report_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_orders_animal_id",
                table: "surgical_orders",
                column: "animal_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_orders_clinical_attention_id",
                table: "surgical_orders",
                column: "clinical_attention_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_orders_operating_room_id",
                table: "surgical_orders",
                column: "operating_room_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_orders_recommended_service_id",
                table: "surgical_orders",
                column: "recommended_service_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_orders_requested_by_id",
                table: "surgical_orders",
                column: "requested_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_reports_anesthesiologist_id",
                table: "surgical_reports",
                column: "anesthesiologist_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_reports_assistant_id",
                table: "surgical_reports",
                column: "assistant_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_reports_attention_id",
                table: "surgical_reports",
                column: "attention_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_surgical_reports_operating_room_id",
                table: "surgical_reports",
                column: "operating_room_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgical_reports_surgeon_id",
                table: "surgical_reports",
                column: "surgeon_id");

            migrationBuilder.CreateIndex(
                name: "ix_treasury_account_movements_treasury_account_id",
                table: "treasury_account_movements",
                column: "treasury_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_treasury_accounts_name",
                table: "treasury_accounts",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_treatment_schedule_products_product_id",
                table: "treatment_schedule_products",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_treatment_schedule_products_treatment_schedule_id",
                table: "treatment_schedule_products",
                column: "treatment_schedule_id");

            migrationBuilder.CreateIndex(
                name: "ix_treatment_schedules_completed_by_employee_id",
                table: "treatment_schedules",
                column: "completed_by_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_treatment_schedules_hospitalization_id",
                table: "treatment_schedules",
                column: "hospitalization_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_user_id",
                table: "user_roles",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_employee_id",
                table: "users",
                column: "employee_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_location_ping_employee_id",
                table: "vehicle_location_ping",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_location_ping_timestamp",
                table: "vehicle_location_ping",
                column: "timestamp");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_location_ping_vehicle_id",
                table: "vehicle_location_ping",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_assigned_vet_employee_id",
                table: "vehicles",
                column: "assigned_vet_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_home_branch_id",
                table: "vehicles",
                column: "home_branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_license_plate",
                table: "vehicles",
                column: "license_plate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_name",
                table: "vehicles",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_anesthetic_drugs_surgical_reports_surgical_report_id",
                table: "anesthetic_drugs",
                column: "surgical_report_id",
                principalTable: "surgical_reports",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_attentions_surgical_orders_surgical_order_id",
                table: "attentions",
                column: "surgical_order_id",
                principalTable: "surgical_orders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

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
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS audit_logs_no_update_delete ON audit_logs;
                DROP TRIGGER IF EXISTS audit_logs_no_truncate ON audit_logs;
                DROP FUNCTION IF EXISTS audit_logs_append_only();
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_animal_customer_customer_id",
                table: "animal");

            migrationBuilder.DropForeignKey(
                name: "fk_appointments_animal_animal_id",
                table: "appointments");

            migrationBuilder.DropForeignKey(
                name: "fk_attentions_animal_animal_id",
                table: "attentions");

            migrationBuilder.DropForeignKey(
                name: "fk_surgical_orders_animal_animal_id",
                table: "surgical_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_appointments_branches_branch_id",
                table: "appointments");

            migrationBuilder.DropForeignKey(
                name: "fk_attentions_branches_branch_id",
                table: "attentions");

            migrationBuilder.DropForeignKey(
                name: "fk_operating_rooms_branches_branch_id",
                table: "operating_rooms");

            migrationBuilder.DropForeignKey(
                name: "fk_appointments_employees_employee_id",
                table: "appointments");

            migrationBuilder.DropForeignKey(
                name: "fk_attentions_employees_attending_employee_id",
                table: "attentions");

            migrationBuilder.DropForeignKey(
                name: "fk_surgical_orders_employees_requested_by_id",
                table: "surgical_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_attentions_appointments_appointment_id",
                table: "attentions");

            migrationBuilder.DropForeignKey(
                name: "fk_attentions_clinical_services_clinical_service_id",
                table: "attentions");

            migrationBuilder.DropForeignKey(
                name: "fk_surgical_orders_clinical_services_recommended_service_id",
                table: "surgical_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_attentions_surgical_orders_surgical_order_id",
                table: "attentions");

            migrationBuilder.DropTable(
                name: "account_payable_payments");

            migrationBuilder.DropTable(
                name: "anesthetic_drugs");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "branch_clinical_services");

            migrationBuilder.DropTable(
                name: "cash_session_movements");

            migrationBuilder.DropTable(
                name: "catalog_items");

            migrationBuilder.DropTable(
                name: "clinical_appointment_details");

            migrationBuilder.DropTable(
                name: "clinical_service_product");

            migrationBuilder.DropTable(
                name: "clinical_service_required_products");

            migrationBuilder.DropTable(
                name: "employee_branch");

            migrationBuilder.DropTable(
                name: "evolution_notes");

            migrationBuilder.DropTable(
                name: "field_route_stop");

            migrationBuilder.DropTable(
                name: "field_tasks");

            migrationBuilder.DropTable(
                name: "field_team_status");

            migrationBuilder.DropTable(
                name: "field_visit_attachments");

            migrationBuilder.DropTable(
                name: "field_visit_biosecurity");

            migrationBuilder.DropTable(
                name: "field_visit_companions");

            migrationBuilder.DropTable(
                name: "field_visit_product_usage");

            migrationBuilder.DropTable(
                name: "field_visit_report");

            migrationBuilder.DropTable(
                name: "field_visit_service_animals");

            migrationBuilder.DropTable(
                name: "field_visit_service_groups");

            migrationBuilder.DropTable(
                name: "field_visit_service_products");

            migrationBuilder.DropTable(
                name: "grooming_appointment_details");

            migrationBuilder.DropTable(
                name: "grooming_materials_used");

            migrationBuilder.DropTable(
                name: "health_plan_service_items");

            migrationBuilder.DropTable(
                name: "hospitalization_vital_signs");

            migrationBuilder.DropTable(
                name: "inventory_movement_product");

            migrationBuilder.DropTable(
                name: "kardex_movement");

            migrationBuilder.DropTable(
                name: "laboratory_result_values");

            migrationBuilder.DropTable(
                name: "laboratory_test_laboratories");

            migrationBuilder.DropTable(
                name: "medical_record_entries");

            migrationBuilder.DropTable(
                name: "medication_administrations");

            migrationBuilder.DropTable(
                name: "password_reset_tokens");

            migrationBuilder.DropTable(
                name: "post_operative_indications");

            migrationBuilder.DropTable(
                name: "preference_values");

            migrationBuilder.DropTable(
                name: "prescription_template_medications");

            migrationBuilder.DropTable(
                name: "product_administration_routes");

            migrationBuilder.DropTable(
                name: "product_branch");

            migrationBuilder.DropTable(
                name: "product_stock_movements");

            migrationBuilder.DropTable(
                name: "product_vehicle_stock");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "reminders");

            migrationBuilder.DropTable(
                name: "sale_details");

            migrationBuilder.DropTable(
                name: "sale_payments");

            migrationBuilder.DropTable(
                name: "surgical_appointment_details");

            migrationBuilder.DropTable(
                name: "surgical_materials");

            migrationBuilder.DropTable(
                name: "treasury_account_movements");

            migrationBuilder.DropTable(
                name: "treatment_schedule_products");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "vehicle_location_ping");

            migrationBuilder.DropTable(
                name: "accounts_payable");

            migrationBuilder.DropTable(
                name: "clinical_service_items");

            migrationBuilder.DropTable(
                name: "field_route_day");

            migrationBuilder.DropTable(
                name: "field_visit_service_items");

            migrationBuilder.DropTable(
                name: "grooming_sessions");

            migrationBuilder.DropTable(
                name: "health_plans");

            migrationBuilder.DropTable(
                name: "inventory_movement");

            migrationBuilder.DropTable(
                name: "laboratory_request_items");

            migrationBuilder.DropTable(
                name: "laboratory_test_parameters");

            migrationBuilder.DropTable(
                name: "prescription_templates");

            migrationBuilder.DropTable(
                name: "product_batch");

            migrationBuilder.DropTable(
                name: "product_sale_mode");

            migrationBuilder.DropTable(
                name: "cash_sessions");

            migrationBuilder.DropTable(
                name: "sales");

            migrationBuilder.DropTable(
                name: "surgical_reports");

            migrationBuilder.DropTable(
                name: "treasury_accounts");

            migrationBuilder.DropTable(
                name: "treatment_schedules");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "field_visits");

            migrationBuilder.DropTable(
                name: "suppliers");

            migrationBuilder.DropTable(
                name: "laboratory_requests");

            migrationBuilder.DropTable(
                name: "laboratory_tests");

            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "hospitalizations");

            migrationBuilder.DropTable(
                name: "farms");

            migrationBuilder.DropTable(
                name: "vehicles");

            migrationBuilder.DropTable(
                name: "laboratories");

            migrationBuilder.DropTable(
                name: "category_product");

            migrationBuilder.DropTable(
                name: "cages");

            migrationBuilder.DropTable(
                name: "geo_zones");

            migrationBuilder.DropTable(
                name: "customer");

            migrationBuilder.DropTable(
                name: "document_type");

            migrationBuilder.DropTable(
                name: "animal");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "companies");

            migrationBuilder.DropTable(
                name: "employees");

            migrationBuilder.DropTable(
                name: "appointments");

            migrationBuilder.DropTable(
                name: "clinical_services");

            migrationBuilder.DropTable(
                name: "surgical_orders");

            migrationBuilder.DropTable(
                name: "clinical_attention");

            migrationBuilder.DropTable(
                name: "operating_rooms");

            migrationBuilder.DropTable(
                name: "attentions");
        }
    }
}
