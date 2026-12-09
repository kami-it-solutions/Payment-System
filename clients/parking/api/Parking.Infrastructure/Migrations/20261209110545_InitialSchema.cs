using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "zone",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    min_duration_minutes = table.Column<short>(type: "smallint", nullable: false),
                    max_duration_minutes = table.Column<short>(type: "smallint", nullable: true),
                    duration_step_minutes = table.Column<short>(type: "smallint", nullable: false),
                    extension_allowed = table.Column<bool>(type: "boolean", nullable: false),
                    max_extensions = table.Column<short>(type: "smallint", nullable: true),
                    restart_cooldown_minutes = table.Column<short>(type: "smallint", nullable: true),
                    day_ticket_price = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_zone", x => x.id);
                    table.CheckConstraint("ck_zone_day_ticket_price_positive", "day_ticket_price IS NULL OR day_ticket_price > 0");
                    table.CheckConstraint("ck_zone_duration_step_positive", "duration_step_minutes > 0");
                    table.CheckConstraint("ck_zone_max_duration", "max_duration_minutes IS NULL OR max_duration_minutes >= min_duration_minutes");
                    table.CheckConstraint("ck_zone_min_duration", "min_duration_minutes >= duration_step_minutes");
                });

            migrationBuilder.CreateTable(
                name: "zone_tariff",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    zone_id = table.Column<Guid>(type: "uuid", nullable: false),
                    days_of_week = table.Column<short>(type: "smallint", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    price_per_hour = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_zone_tariff", x => x.id);
                    table.CheckConstraint("ck_zone_tariff_days_of_week", "days_of_week BETWEEN 1 AND 127");
                    table.CheckConstraint("ck_zone_tariff_price_positive", "price_per_hour > 0");
                    table.CheckConstraint("ck_zone_tariff_time_range", "start_time < end_time");
                    table.ForeignKey(
                        name: "fk_zone_tariff_zone_zone_id",
                        column: x => x.zone_id,
                        principalTable: "zone",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_zone_code",
                table: "zone",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_zone_tariff_zone_id",
                table: "zone_tariff",
                column: "zone_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "zone_tariff");

            migrationBuilder.DropTable(
                name: "zone");
        }
    }
}
