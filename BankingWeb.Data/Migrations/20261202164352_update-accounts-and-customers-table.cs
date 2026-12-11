using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BankingWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class updateaccountsandcustomerstable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Address2",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Address2",
                table: "AspNetUsers",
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
                value: "405b4fd9-c844-4532-9526-ccc580655948");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "e3069b54-6f9f-45c5-93e1-7e638e62078c",
                column: "ConcurrencyStamp",
                value: "e2557a06-07df-4464-bf6f-a42c309ba7e9");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "408aa945-3d84-4421-8342-7269ec64d949",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "89820a64-b6fb-446d-aff2-55056f53b382", "AQAAAAIAAYagAAAAEHlmuX55yZ+nmruVIxRr/RfoFwf7VXoDCswZXsvMIn2RAb6qEkTdk/Jq/AsYimtSDA==", "c2d9d296-a007-4542-b6f5-ba7fddcac2c8" });
        }
    }
}
