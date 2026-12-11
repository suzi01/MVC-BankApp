using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BankingWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class updatetables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.InsertData(
                table: "Status",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Active" },
                    { 2, "Inactive" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Status",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Status",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "db35878c-621d-4034-9c02-e39b0bbc0790",
                column: "ConcurrencyStamp",
                value: "32b5f1db-fee1-4cc3-a565-c081041cc9dc");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "e3069b54-6f9f-45c5-93e1-7e638e62078c",
                column: "ConcurrencyStamp",
                value: "bb1bf490-cca7-4c41-8215-f016573e200f");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "408aa945-3d84-4421-8342-7269ec64d949",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "1a7f37de-d0da-457c-a684-86e465788111", "AQAAAAIAAYagAAAAEMzkJBtQ1sgNIC8yzoHs1g9GU4qLdUgLojHOdLXvi7PzQ+PbQpav1U4aHjc/krnWnw==", "ba57af83-f0ea-4104-a02c-41143f694a60" });
        }
    }
}
