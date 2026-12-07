using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class TrenerProfileUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TrainerProfiles_Users_user_idID",
                table: "TrainerProfiles");

            migrationBuilder.DropIndex(
                name: "IX_TrainerProfiles_user_idID",
                table: "TrainerProfiles");

            migrationBuilder.RenameColumn(
                name: "user_idID",
                table: "TrainerProfiles",
                newName: "user_id");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.RenameColumn(
                name: "user_id",
                table: "TrainerProfiles",
                newName: "user_idID");

            migrationBuilder.CreateIndex(
                name: "IX_TrainerProfiles_user_idID",
                table: "TrainerProfiles",
                column: "user_idID");

            migrationBuilder.AddForeignKey(
                name: "FK_TrainerProfiles_Users_user_idID",
                table: "TrainerProfiles",
                column: "user_idID",
                principalTable: "Users",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
