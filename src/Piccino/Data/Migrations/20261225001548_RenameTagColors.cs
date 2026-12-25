using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Piccino.Data.Migrations
{
    public partial class RenameTagColors : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Tags SET Color = 'Orange' WHERE Color = 'Yellow'");
            migrationBuilder.Sql("UPDATE Tags SET Color = 'Pink' WHERE Color = 'Red'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Tags SET Color = 'Yellow' WHERE Color = 'Orange'");
            migrationBuilder.Sql("UPDATE Tags SET Color = 'Red' WHERE Color = 'Pink'");
        }
    }
}
