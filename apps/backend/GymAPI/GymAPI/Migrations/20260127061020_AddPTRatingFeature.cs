using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddPTRatingFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AverageRating",
                table: "Trainers",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0.0m);

            migrationBuilder.AddColumn<int>(
                name: "TotalRatings",
                table: "Trainers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PTRatings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookingId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TrainerId = table.Column<int>(type: "int", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Review = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PTRatings", x => x.Id);
                    table.CheckConstraint("CK_PTRating_Rating", "Rating >= 1 AND Rating <= 5");
                    table.ForeignKey(
                        name: "FK_PTRatings_PTBookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "PTBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PTRatings_Trainers_TrainerId",
                        column: x => x.TrainerId,
                        principalTable: "Trainers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PTRatings_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Trainer_AverageRating",
                table: "Trainers",
                sql: "AverageRating >= 0 AND AverageRating <= 5");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Trainer_TotalRatings",
                table: "Trainers",
                sql: "TotalRatings >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_PTRatings_BookingId",
                table: "PTRatings",
                column: "BookingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PTRatings_CreatedAt",
                table: "PTRatings",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_PTRatings_TrainerId",
                table: "PTRatings",
                column: "TrainerId");

            migrationBuilder.CreateIndex(
                name: "IX_PTRatings_UserId",
                table: "PTRatings",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PTRatings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Trainer_AverageRating",
                table: "Trainers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Trainer_TotalRatings",
                table: "Trainers");

            migrationBuilder.DropColumn(
                name: "AverageRating",
                table: "Trainers");

            migrationBuilder.DropColumn(
                name: "TotalRatings",
                table: "Trainers");
        }
    }
}
