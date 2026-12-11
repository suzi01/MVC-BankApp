using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BankingWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class update_card_entity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ApplicationUserId",
                table: "Cards",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ApplicationUserId",
                table: "Cards",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "db35878c-621d-4034-9c02-e39b0bbc0790",
                column: "ConcurrencyStamp",
                value: "911be042-ddf3-42e2-bcd3-259bdf8c983b");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "e3069b54-6f9f-45c5-93e1-7e638e62078c",
                column: "ConcurrencyStamp",
                value: "a0101604-86bb-442e-98df-3c1701cc33c7");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "408aa945-3d84-4421-8342-7269ec64d949",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "d34c82fe-03dd-4400-ba5a-6bde099a3122", "AQAAAAIAAYagAAAAEI8f5d9v48X1zTgK0MNmt9vhbuOO3UtVBClNfg+2WJgqE5hoPTODHu48iZ4l2Mv1SA==", "11b5719e-579f-445c-b246-3afde649be8e" });
        }
    }
}
