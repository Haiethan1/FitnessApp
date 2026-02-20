using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceWorkoutTypeWithCategoryAndActivityType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Type",
                table: "Workouts",
                newName: "Category");

            migrationBuilder.AddColumn<string>(
                name: "ActivityType",
                table: "Workouts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Workouts_Category",
                table: "Workouts",
                column: "Category");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Workouts_Category",
                table: "Workouts");

            migrationBuilder.DropColumn(
                name: "ActivityType",
                table: "Workouts");

            migrationBuilder.RenameColumn(
                name: "Category",
                table: "Workouts",
                newName: "Type");
        }
    }
}
