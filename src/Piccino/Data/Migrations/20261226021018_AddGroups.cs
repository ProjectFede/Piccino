using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Piccino.Data.Migrations
{
    public partial class AddGroups : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Groups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false, collation: "NOCASE")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GroupLinks",
                columns: table => new
                {
                    LinkGroupId = table.Column<int>(type: "INTEGER", nullable: false),
                    LinksId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroupLinks", x => new { x.LinkGroupId, x.LinksId });
                    table.ForeignKey(
                        name: "FK_GroupLinks_Groups_LinkGroupId",
                        column: x => x.LinkGroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GroupLinks_ShortLinks_LinksId",
                        column: x => x.LinksId,
                        principalTable: "ShortLinks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GroupLinks_LinksId",
                table: "GroupLinks",
                column: "LinksId");

            migrationBuilder.CreateIndex(
                name: "IX_Groups_Name",
                table: "Groups",
                column: "Name",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GroupLinks");

            migrationBuilder.DropTable(
                name: "Groups");
        }
    }
}
