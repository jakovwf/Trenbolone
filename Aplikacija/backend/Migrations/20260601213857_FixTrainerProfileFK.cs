using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class FixTrainerProfileFK : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TrainerProfiles_Users_userID",
                table: "TrainerProfiles");

            migrationBuilder.DropIndex(
                name: "IX_TrainerProfiles_userID",
                table: "TrainerProfiles");

            migrationBuilder.DropColumn(
                name: "userID",
                table: "TrainerProfiles");

            migrationBuilder.CreateIndex(
                name: "IX_TrainerProfiles_user_id",
                table: "TrainerProfiles",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_TrainerProfiles_Users_user_id",
                table: "TrainerProfiles",
                column: "user_id",
                principalTable: "Users",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TrainerProfiles_Users_user_id",
                table: "TrainerProfiles");

            migrationBuilder.DropIndex(
                name: "IX_TrainerProfiles_user_id",
                table: "TrainerProfiles");

            migrationBuilder.AddColumn<int>(
                name: "userID",
                table: "TrainerProfiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_TrainerProfiles_userID",
                table: "TrainerProfiles",
                column: "userID");

            migrationBuilder.AddForeignKey(
                name: "FK_TrainerProfiles_Users_userID",
                table: "TrainerProfiles",
                column: "userID",
                principalTable: "Users",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
