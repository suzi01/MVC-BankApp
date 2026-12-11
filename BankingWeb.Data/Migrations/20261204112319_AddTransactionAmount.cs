using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BankingWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Amount",
                table: "Transactions",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "db35878c-621d-4034-9c02-e39b0bbc0790",
                column: "ConcurrencyStamp",
                value: "fe586957-0af6-48f9-9b1e-e8fbacd7ae09");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "e3069b54-6f9f-45c5-93e1-7e638e62078c",
                column: "ConcurrencyStamp",
                value: "475315e9-b556-480c-acc8-59824233b1df");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "408aa945-3d84-4421-8342-7269ec64d949",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "8ac1bed2-e404-4da9-885f-9eb81863abf4", "AQAAAAIAAYagAAAAEF0sWvqDmtzGjUeszX3UTbcItABnHgeJRr2xai3Km3d3SkQSY5wQDOaFJaON9U/5YA==", "d0454bea-d6b4-4aff-b927-b482f5ae1ad6" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Amount",
                table: "Transactions");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "db35878c-621d-4034-9c02-e39b0bbc0790",
                column: "ConcurrencyStamp",
                value: "08700866-1220-4373-aa0a-f96d84fd9203");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "e3069b54-6f9f-45c5-93e1-7e638e62078c",
                column: "ConcurrencyStamp",
                value: "8e29a377-3421-4915-b64f-02d1580a9d38");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "408aa945-3d84-4421-8342-7269ec64d949",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "a91c4a79-5df1-4fe9-8c6b-61079b58dbbd", "AQAAAAIAAYagAAAAECPZdbsWKEzBIRuVA1xKtjMYk0uqVtqEDzL4Xi1uIuM+Z5L3dlZeNhpFYCiDh5bxrg==", "92fbcff3-df0f-4355-992e-2799e9f294cd" });
        }
    }
}
