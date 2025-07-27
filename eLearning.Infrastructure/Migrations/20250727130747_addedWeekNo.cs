using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eLearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class addedWeekNo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WeekNumber",
                table: "Weeks",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WeekNumber",
                table: "Weeks");
        }
    }
}
