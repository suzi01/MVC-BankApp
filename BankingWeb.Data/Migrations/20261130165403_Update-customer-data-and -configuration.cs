using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BankingWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class Updatecustomerdataandconfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address1",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Address2",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Postcode",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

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
                columns: new[] { "Address1", "Address2", "City", "ConcurrencyStamp", "PasswordHash", "Postcode", "SecurityStamp" },
                values: new object[] { "Beagel street", "", "London", "1a7f37de-d0da-457c-a684-86e465788111", "AQAAAAIAAYagAAAAEMzkJBtQ1sgNIC8yzoHs1g9GU4qLdUgLojHOdLXvi7PzQ+PbQpav1U4aHjc/krnWnw==", "LND 23P", "ba57af83-f0ea-4104-a02c-41143f694a60" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address1",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Address2",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "City",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Postcode",
                table: "AspNetUsers");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "db35878c-621d-4034-9c02-e39b0bbc0790",
                column: "ConcurrencyStamp",
                value: "67c0dc9f-5a4c-4141-bd62-4c5f6e6bcfab");

            migrationBuilder.UpdateData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "e3069b54-6f9f-45c5-93e1-7e638e62078c",
                column: "ConcurrencyStamp",
                value: "d2761542-4d25-4ae8-98d1-2fba951d350e");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "408aa945-3d84-4421-8342-7269ec64d949",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "6c8936fc-a29c-4f05-8314-5c5ab62886bd", "AQAAAAIAAYagAAAAEPrCAh5HZLBYER2jaErPEBSrpbSs2MzqdfE1cwIOILbwkea/6fXooe+VGTXMX7xUqA==", "20a7fb6c-17c3-40a1-bdc2-a810dda858b9" });
        }
    }
}
