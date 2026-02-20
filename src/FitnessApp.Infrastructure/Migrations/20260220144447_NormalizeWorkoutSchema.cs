using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeWorkoutSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DistanceMeters",
                table: "Workouts");

            migrationBuilder.DropColumn(
                name: "ElevationGainMeters",
                table: "Workouts");

            migrationBuilder.AddColumn<int>(
                name: "CaloriesBurned",
                table: "Workouts",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Workouts",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HeartRatePoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkoutId = table.Column<Guid>(type: "uuid", nullable: false),
                    BeatsPerMinute = table.Column<int>(type: "integer", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HeartRatePoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HeartRatePoints_Workouts_WorkoutId",
                        column: x => x.WorkoutId,
                        principalTable: "Workouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkoutId = table.Column<Guid>(type: "uuid", nullable: false),
                    DistanceMeters = table.Column<double>(type: "double precision", nullable: true),
                    ElevationGainMeters = table.Column<double>(type: "double precision", nullable: true),
                    AvgHeartRate = table.Column<int>(type: "integer", nullable: true),
                    MaxHeartRate = table.Column<int>(type: "integer", nullable: true),
                    AvgPaceSecondsPerKm = table.Column<double>(type: "double precision", nullable: true),
                    MaxSpeedMetersPerSecond = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutSummaries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkoutSummaries_Workouts_WorkoutId",
                        column: x => x.WorkoutId,
                        principalTable: "Workouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HeartRatePoints_WorkoutId",
                table: "HeartRatePoints",
                column: "WorkoutId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutSummaries_WorkoutId",
                table: "WorkoutSummaries",
                column: "WorkoutId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HeartRatePoints");

            migrationBuilder.DropTable(
                name: "WorkoutSummaries");

            migrationBuilder.DropColumn(
                name: "CaloriesBurned",
                table: "Workouts");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Workouts");

            migrationBuilder.AddColumn<double>(
                name: "DistanceMeters",
                table: "Workouts",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "ElevationGainMeters",
                table: "Workouts",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);
        }
    }
}
