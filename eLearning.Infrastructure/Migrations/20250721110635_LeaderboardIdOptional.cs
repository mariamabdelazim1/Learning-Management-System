using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eLearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LeaderboardIdOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Leaderboards_LeaderboardId",
                table: "Users");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Leaderboards_LeaderboardId",
                table: "Users",
                column: "LeaderboardId",
                principalTable: "Leaderboards",
                principalColumn: "LeaderboardId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Leaderboards_LeaderboardId",
                table: "Users");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Leaderboards_LeaderboardId",
                table: "Users",
                column: "LeaderboardId",
                principalTable: "Leaderboards",
                principalColumn: "LeaderboardId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
