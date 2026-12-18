using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bank.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQrPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AmountRsd",
                table: "PaymentRequests",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRate",
                table: "PaymentRequests",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QrReference",
                table: "PaymentRequests",
                type: "nvarchar(25)",
                maxLength: 25,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRequests_QrReference",
                table: "PaymentRequests",
                column: "QrReference",
                unique: true,
                filter: "[QrReference] IS NOT NULL");

            // Test account numbers with correct control digits (mod 97), needed for a valid IPS QR code.
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000173' WHERE AccountNumber = '160000000000000101'");
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000270' WHERE AccountNumber = '160000000000000202'");
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000367' WHERE AccountNumber = '160000000000000303'");
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000949' WHERE AccountNumber = '160000000000000909'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000101' WHERE AccountNumber = '160000000000000173'");
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000202' WHERE AccountNumber = '160000000000000270'");
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000303' WHERE AccountNumber = '160000000000000367'");
            migrationBuilder.Sql("UPDATE Accounts SET AccountNumber = '160000000000000909' WHERE AccountNumber = '160000000000000949'");

            migrationBuilder.DropIndex(
                name: "IX_PaymentRequests_QrReference",
                table: "PaymentRequests");

            migrationBuilder.DropColumn(
                name: "AmountRsd",
                table: "PaymentRequests");

            migrationBuilder.DropColumn(
                name: "ExchangeRate",
                table: "PaymentRequests");

            migrationBuilder.DropColumn(
                name: "QrReference",
                table: "PaymentRequests");
        }
    }
}
