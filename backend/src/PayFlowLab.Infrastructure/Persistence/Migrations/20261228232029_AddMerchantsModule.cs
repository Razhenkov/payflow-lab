using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayFlowLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMerchantsModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "merchants");

            migrationBuilder.CreateTable(
                name: "merchants",
                schema: "merchants",
                columns: table => new
                {
                    merchant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    country_code = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    default_currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    merchant_category_code = table.Column<string>(type: "character(4)", fixedLength: true, maxLength: 4, nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_merchants", x => x.merchant_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_merchants_created_at_utc_merchant_id",
                schema: "merchants",
                table: "merchants",
                columns: new[] { "created_at_utc", "merchant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_merchants_status",
                schema: "merchants",
                table: "merchants",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "merchants",
                schema: "merchants");
        }
    }
}
