using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class FixUserMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserMemberships_Memberships_membershipID",
                table: "UserMemberships");

            migrationBuilder.DropIndex(
                name: "IX_UserMemberships_membershipID",
                table: "UserMemberships");

            migrationBuilder.DropColumn(
                name: "membershipID",
                table: "UserMemberships");

            migrationBuilder.CreateIndex(
                name: "IX_UserMemberships_membership_id",
                table: "UserMemberships",
                column: "membership_id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserMemberships_Memberships_membership_id",
                table: "UserMemberships",
                column: "membership_id",
                principalTable: "Memberships",
                principalColumn: "ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserMemberships_Memberships_membership_id",
                table: "UserMemberships");

            migrationBuilder.DropIndex(
                name: "IX_UserMemberships_membership_id",
                table: "UserMemberships");

            migrationBuilder.AddColumn<int>(
                name: "membershipID",
                table: "UserMemberships",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserMemberships_membershipID",
                table: "UserMemberships",
                column: "membershipID");

            migrationBuilder.AddForeignKey(
                name: "FK_UserMemberships_Memberships_membershipID",
                table: "UserMemberships",
                column: "membershipID",
                principalTable: "Memberships",
                principalColumn: "ID");
        }
    }
}
