using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class UpdateUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "profile_img_url",
                table: "TrainerProfiles",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "profile_img_url",
                table: "TrainerProfiles");
        }
    }
}
