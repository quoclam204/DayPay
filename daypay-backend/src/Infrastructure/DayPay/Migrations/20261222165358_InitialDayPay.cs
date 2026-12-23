using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DayPay.Infrastructure.DayPay.Migrations
{
    /// <inheritdoc />
    public partial class InitialDayPay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    username = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    role = table.Column<short>(type: "smallint", nullable: false),
                    status = table.Column<short>(type: "smallint", nullable: false),
                    status_before_lock = table.Column<short>(type: "smallint", nullable: true),
                    must_change_password = table.Column<bool>(type: "boolean", nullable: false),
                    temp_password_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    token_version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.CheckConstraint("ck_users_lock", "(status = 2 AND status_before_lock IN (0,1)) OR (status <> 2 AND status_before_lock IS NULL)");
                    table.CheckConstraint("ck_users_password_pair", "(username IS NULL AND password_hash IS NULL AND role = 2) OR (username IS NOT NULL AND password_hash IS NOT NULL)");
                    table.CheckConstraint("ck_users_role", "role IN (1,2)");
                    table.CheckConstraint("ck_users_status", "status IN (0,1,2)");
                    table.CheckConstraint("ck_users_temp", "(must_change_password = true AND temp_password_expires_at IS NOT NULL) OR (must_change_password = false AND temp_password_expires_at IS NULL)");
                });

            migrationBuilder.CreateTable(
                name: "admin_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_admin_audit_logs_users_actor_user_id",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_admin_audit_logs_users_target_user_id",
                        column: x => x.target_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_external_logins",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    provider_user_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_external_logins", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_external_logins_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "work_periods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    daily_rate = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    status = table.Column<short>(type: "smallint", nullable: false),
                    closed_day_count = table.Column<int>(type: "integer", nullable: true),
                    closed_total = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_periods", x => x.id);
                    table.CheckConstraint("ck_period_closed", "(status = 0 AND end_date IS NULL AND closed_day_count IS NULL AND closed_total IS NULL AND closed_at IS NULL) OR (status = 1 AND end_date >= start_date AND closed_day_count > 0 AND closed_total = closed_day_count * daily_rate AND closed_at IS NOT NULL)");
                    table.CheckConstraint("ck_period_rate", "daily_rate > 0 AND daily_rate = trunc(daily_rate)");
                    table.CheckConstraint("ck_period_status", "status IN (0,1)");
                    table.ForeignKey(
                        name: "FK_work_periods_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "attendances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    work_period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    work_date = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendances", x => x.id);
                    table.ForeignKey(
                        name: "FK_attendances_work_periods_work_period_id",
                        column: x => x.work_period_id,
                        principalTable: "work_periods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_admin_audit_logs_actor_user_id",
                table: "admin_audit_logs",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_admin_audit_logs_target_user_id_created_at",
                table: "admin_audit_logs",
                columns: new[] { "target_user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_attendances_work_period_id_work_date",
                table: "attendances",
                columns: new[] { "work_period_id", "work_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_external_logins_provider_provider_user_id",
                table: "user_external_logins",
                columns: new[] { "provider", "provider_user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_external_logins_user_id_provider",
                table: "user_external_logins",
                columns: new[] { "user_id", "provider" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_role",
                table: "users",
                column: "role",
                unique: true,
                filter: "role = 1");

            migrationBuilder.CreateIndex(
                name: "IX_users_status_role",
                table: "users",
                columns: new[] { "status", "role" });

            migrationBuilder.CreateIndex(
                name: "IX_users_username",
                table: "users",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_work_periods_user_id",
                table: "work_periods",
                column: "user_id",
                unique: true,
                filter: "status = 0");

            migrationBuilder.CreateIndex(
                name: "IX_work_periods_user_id_start_date",
                table: "work_periods",
                columns: new[] { "user_id", "start_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "admin_audit_logs");

            migrationBuilder.DropTable(
                name: "attendances");

            migrationBuilder.DropTable(
                name: "user_external_logins");

            migrationBuilder.DropTable(
                name: "work_periods");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
