using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddParkingOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vehicle",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plate = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "parking_order",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    pricing = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plate = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    zone_id = table.Column<Guid>(type: "uuid", nullable: false),
                    duration_minutes = table.Column<short>(type: "smallint", nullable: false),
                    merchant_order_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    psp_transaction_id = table.Column<Guid>(type: "uuid", nullable: true),
                    checkout_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parking_order", x => x.id);
                    table.CheckConstraint("ck_parking_order_amount_positive", "amount > 0");
                    table.CheckConstraint("ck_parking_order_duration_positive", "duration_minutes > 0");
                    table.ForeignKey(
                        name: "fk_parking_order_vehicle_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicle",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_parking_order_zone_zone_id",
                        column: x => x.zone_id,
                        principalTable: "zone",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_parking_order_merchant_order_id",
                table: "parking_order",
                column: "merchant_order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_parking_order_plate_zone_id",
                table: "parking_order",
                columns: new[] { "plate", "zone_id" },
                unique: true,
                filter: "status = 'Pending' AND type = 'NewSession'");

            migrationBuilder.CreateIndex(
                name: "ix_parking_order_user_id_idempotency_key",
                table: "parking_order",
                columns: new[] { "user_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_parking_order_vehicle_id",
                table: "parking_order",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_parking_order_zone_id",
                table: "parking_order",
                column: "zone_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_user_id_plate",
                table: "vehicle",
                columns: new[] { "user_id", "plate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "parking_order");

            migrationBuilder.DropTable(
                name: "vehicle");
        }
    }
}
