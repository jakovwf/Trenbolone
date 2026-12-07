using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class MembershipChange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "price",
                table: "Memberships",
                newName: "Price");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "Memberships",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "Memberships",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "ID",
                table: "Memberships",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "is_deleted",
                table: "Memberships",
                newName: "IsDeleted");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "Memberships",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "duration_days",
                table: "Memberships",
                newName: "DurationDays");

            migrationBuilder.AlterColumn<string>(
                name: "qr_code_token",
                table: "Users",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.InsertData(
                table: "Memberships",
                columns: new[] { "Id", "Description", "DurationDays", "IsActive", "IsDeleted", "Name", "Price" },
                values: new object[,]
                {
                    { 1, "Mesečna članarina", 30, true, false, "Mesečna", 2000.0 },
                    { 2, "Tromesečna članarina", 90, true, false, "Tromesečna", 5000.0 },
                    { 3, "Polugodišnja članarina", 180, true, false, "Polugodišnja", 9000.0 },
                    { 4, "Godišnja članarina", 365, true, false, "Godišnja", 15000.0 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Memberships",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Memberships",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Memberships",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Memberships",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.RenameColumn(
                name: "Price",
                table: "Memberships",
                newName: "price");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Memberships",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "Memberships",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Memberships",
                newName: "ID");

            migrationBuilder.RenameColumn(
                name: "IsDeleted",
                table: "Memberships",
                newName: "is_deleted");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "Memberships",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "DurationDays",
                table: "Memberships",
                newName: "duration_days");

            migrationBuilder.AlterColumn<string>(
                name: "qr_code_token",
                table: "Users",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
