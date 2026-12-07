using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class SecurityValidationHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserMemberships_user_id",
                table: "UserMemberships");

            migrationBuilder.DropIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments");

            migrationBuilder.AddColumn<string>(
                name: "normalized_email",
                table: "Users",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "normalized_username",
                table: "Users",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE "Users"
                SET normalized_email = lower(trim(email)),
                    normalized_username = lower(trim(username))
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_normalized_email",
                table: "Users",
                column: "normalized_email",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_Users_normalized_username",
                table: "Users",
                column: "normalized_username",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_UserMemberships_user_id",
                table: "UserMemberships",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments",
                column: "trainerAvailabilityID",
                unique: true,
                filter: "status = 'Zakazano'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TrainerAvailabilities_End_After_Start",
                table: "TrainerAvailabilities",
                sql: "end_time > start_time");

            migrationBuilder.Sql("""
                UPDATE "Products"
                SET slug = trim(both '-' from regexp_replace(lower(trim(slug)), '[^a-z0-9]+', '-', 'g'))
                WHERE slug IS NOT NULL
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Products_slug",
                table: "Products",
                column: "slug",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_Price_NonNegative",
                table: "Products",
                sql: "price >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_Stock_NonNegative",
                table: "Products",
                sql: "stock_quantity >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Memberships_Duration_Positive",
                table: "Memberships",
                sql: "\"DurationDays\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Memberships_Price_Positive",
                table: "Memberships",
                sql: "\"Price\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_normalized_email",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_normalized_username",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_UserMemberships_user_id",
                table: "UserMemberships");

            migrationBuilder.DropIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TrainerAvailabilities_End_After_Start",
                table: "TrainerAvailabilities");

            migrationBuilder.DropIndex(
                name: "IX_Products_slug",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_Price_NonNegative",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_Stock_NonNegative",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Memberships_Duration_Positive",
                table: "Memberships");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Memberships_Price_Positive",
                table: "Memberships");

            migrationBuilder.DropColumn(
                name: "normalized_email",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "normalized_username",
                table: "Users");

            migrationBuilder.CreateIndex(
                name: "IX_UserMemberships_user_id",
                table: "UserMemberships",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments",
                column: "trainerAvailabilityID");
        }
    }
}
