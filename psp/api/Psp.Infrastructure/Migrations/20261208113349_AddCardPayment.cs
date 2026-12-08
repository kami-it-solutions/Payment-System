using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Psp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCardPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "card_stan",
                minValue: 1L,
                maxValue: 999999L,
                cyclic: true);

            migrationBuilder.CreateTable(
                name: "card_merchant_config",
                columns: table => new
                {
                    merchant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bank_merchant_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_card_merchant_config", x => x.merchant_id);
                    table.ForeignKey(
                        name: "fk_card_merchant_config_merchant_merchant_id",
                        column: x => x.merchant_id,
                        principalTable: "merchant",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_attempt",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_method_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    redirect_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_attempt", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_attempt_payment_method_payment_method_id",
                        column: x => x.payment_method_id,
                        principalTable: "payment_method",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_attempt_transaction_transaction_id",
                        column: x => x.transaction_id,
                        principalTable: "transaction",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "card_payment",
                columns: table => new
                {
                    payment_attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bank_merchant_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    stan = table.Column<string>(type: "character(6)", fixedLength: true, maxLength: 6, nullable: false),
                    psp_timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    payment_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_card_payment", x => x.payment_attempt_id);
                    table.ForeignKey(
                        name: "fk_card_payment_payment_attempt_payment_attempt_id",
                        column: x => x.payment_attempt_id,
                        principalTable: "payment_attempt",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_card_payment_bank_merchant_id_stan_psp_timestamp",
                table: "card_payment",
                columns: new[] { "bank_merchant_id", "stan", "psp_timestamp" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_card_payment_payment_id",
                table: "card_payment",
                column: "payment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_attempt_payment_method_id",
                table: "payment_attempt",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_attempt_transaction_id",
                table: "payment_attempt",
                column: "transaction_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "card_merchant_config");

            migrationBuilder.DropTable(
                name: "card_payment");

            migrationBuilder.DropTable(
                name: "payment_attempt");

            migrationBuilder.DropSequence(
                name: "card_stan");
        }
    }
}
