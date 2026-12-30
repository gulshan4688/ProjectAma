using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectAma.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLevels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Questions_PlanOrder",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "PlanOrder",
                table: "Questions");

            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "UserSettings",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.CreateTable(
                name: "PlanItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Level = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    QuestionId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanItems_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PracticeProblems",
                columns: table => new
                {
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    Statement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Input = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Output = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Cpp = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Java = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Examples = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticeProblems", x => x.QuestionId);
                    table.ForeignKey(
                        name: "FK_PracticeProblems_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlanItems_Level_Position",
                table: "PlanItems",
                columns: new[] { "Level", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanItems_QuestionId_Level",
                table: "PlanItems",
                columns: new[] { "QuestionId", "Level" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlanItems");

            migrationBuilder.DropTable(
                name: "PracticeProblems");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "UserSettings");

            migrationBuilder.AddColumn<int>(
                name: "PlanOrder",
                table: "Questions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_PlanOrder",
                table: "Questions",
                column: "PlanOrder",
                unique: true,
                filter: "[PlanOrder] IS NOT NULL");
        }
    }
}
