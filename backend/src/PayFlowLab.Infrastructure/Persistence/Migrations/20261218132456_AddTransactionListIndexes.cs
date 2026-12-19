using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayFlowLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionListIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_transactions_merchant_id_created_at_utc_id",
                table: "transactions",
                columns: new[] { "merchant_id", "created_at_utc", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_transactions_merchant_id_created_at_utc_id",
                table: "transactions");
        }
    }
}
