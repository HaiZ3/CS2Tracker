using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CS2Tracker_Data.Migrations
{
    /// <inheritdoc />
    public partial class MovedMarketHashNameToEntriesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MarketHashName",
                table: "SkinInfos");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Entries");

            migrationBuilder.AddColumn<string>(
                name: "MarketHashName",
                table: "Entries",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MarketHashName",
                table: "Entries");

            migrationBuilder.AddColumn<string>(
                name: "MarketHashName",
                table: "SkinInfos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Entries",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");
        }
    }
}
