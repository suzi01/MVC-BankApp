using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BankingWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class update_card_entity_with_isBlocked_property : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBlocked",
                table: "Cards",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBlocked",
                table: "Cards");
        }
    }
}
