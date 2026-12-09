using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Psp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentResult : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "completed_at",
                table: "payment_attempt",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "paid_at",
                table: "payment_attempt",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "provider_transaction_id",
                table: "payment_attempt",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "result_code",
                table: "payment_attempt",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "completed_at",
                table: "payment_attempt");

            migrationBuilder.DropColumn(
                name: "paid_at",
                table: "payment_attempt");

            migrationBuilder.DropColumn(
                name: "provider_transaction_id",
                table: "payment_attempt");

            migrationBuilder.DropColumn(
                name: "result_code",
                table: "payment_attempt");
        }
    }
}
