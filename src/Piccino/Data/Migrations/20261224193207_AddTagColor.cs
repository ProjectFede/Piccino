using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Piccino.Data.Migrations
{
    public partial class AddTagColor : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "Tags",
                type: "TEXT",
                maxLength: 10,
                nullable: false,
                defaultValue: "Blue");

            migrationBuilder.Sql(
                "UPDATE Tags SET Color = CASE Id % 3 WHEN 1 THEN 'Blue' WHEN 2 THEN 'Green' ELSE 'Purple' END");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Color",
                table: "Tags");
        }
    }
}
