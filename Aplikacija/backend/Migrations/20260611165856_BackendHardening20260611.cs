using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class BackendHardening20260611 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "Users"
                SET adresa = btrim(adresa)
                WHERE adresa IS NOT NULL;

                UPDATE "Users"
                SET adresa = 'Nepoznata adresa'
                WHERE length(coalesce(adresa, '')) < 5;

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM "Users"
                        WHERE length(username) > 32
                           OR length(qr_code_token) > 100
                           OR length(profile_img_url) > 1000
                           OR length(phonenumber) > 32
                           OR length(password) > 256
                           OR length(normalized_username) > 32
                           OR length(normalized_email) > 254
                           OR length(last_name) > 80
                           OR length(first_name) > 80
                           OR length(email) > 254
                           OR length(adresa) > 200
                    ) THEN
                        RAISE EXCEPTION 'Cannot apply BackendHardening20260611: Users contain string values longer than the new configured limits.';
                    END IF;

                    IF EXISTS (
                        SELECT slug
                        FROM "ProductCategories"
                        WHERE NOT is_deleted
                        GROUP BY slug
                        HAVING count(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Cannot apply BackendHardening20260611: duplicate active product category slugs exist.';
                    END IF;

                    IF EXISTS (
                        SELECT payment_intent_id
                        FROM "Orders"
                        WHERE payment_intent_id IS NOT NULL
                        GROUP BY payment_intent_id
                        HAVING count(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Cannot apply BackendHardening20260611: duplicate Stripe payment intent IDs exist.';
                    END IF;

                    IF EXISTS (
                        SELECT "trainerAvailabilityID"
                        FROM "TrainingAppointments"
                        WHERE status IN ('Zakazano', 'Prihvaceno')
                        GROUP BY "trainerAvailabilityID"
                        HAVING count(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Cannot apply BackendHardening20260611: multiple active training appointments exist for the same availability.';
                    END IF;

                    IF EXISTS (
                        SELECT "userID"
                        FROM "GymAccessLogs"
                        WHERE access_granted = TRUE AND exited_at IS NULL
                        GROUP BY "userID"
                        HAVING count(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Cannot apply BackendHardening20260611: users with multiple open gym access logs exist.';
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM "UserMemberships"
                        WHERE end_date <= start_date
                    ) THEN
                        RAISE EXCEPTION 'Cannot apply BackendHardening20260611: UserMembership rows with end_date <= start_date exist.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments");

            migrationBuilder.DropIndex(
                name: "IX_GymAccessLogs_userID",
                table: "GymAccessLogs");

            migrationBuilder.AlterColumn<string>(
                name: "username",
                table: "Users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "qr_code_token",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "profile_img_url",
                table: "Users",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "phonenumber",
                table: "Users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "password",
                table: "Users",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "normalized_username",
                table: "Users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "normalized_email",
                table: "Users",
                type: "character varying(254)",
                maxLength: 254,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "last_name",
                table: "Users",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "first_name",
                table: "Users",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "Users",
                type: "character varying(254)",
                maxLength: 254,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "adresa",
                table: "Users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<int>(
                name: "created_by_user_id",
                table: "FaultReports",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "deleted_at",
                table: "FaultReports",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "deleted_by_user_id",
                table: "FaultReports",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                table: "FaultReports",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserMemberships_End_After_Start",
                table: "UserMemberships",
                sql: "end_date > start_date");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments",
                column: "trainerAvailabilityID",
                unique: true,
                filter: "status IN ('Zakazano', 'Prihvaceno')");

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategories_slug",
                table: "ProductCategories",
                column: "slug",
                unique: true,
                filter: "NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_payment_intent_id",
                table: "Orders",
                column: "payment_intent_id",
                unique: true,
                filter: "payment_intent_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GymAccessLogs_userID",
                table: "GymAccessLogs",
                column: "userID",
                unique: true,
                filter: "access_granted = TRUE AND exited_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UserMemberships_End_After_Start",
                table: "UserMemberships");

            migrationBuilder.DropIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments");

            migrationBuilder.DropIndex(
                name: "IX_ProductCategories_slug",
                table: "ProductCategories");

            migrationBuilder.DropIndex(
                name: "IX_Orders_payment_intent_id",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_GymAccessLogs_userID",
                table: "GymAccessLogs");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "FaultReports");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "FaultReports");

            migrationBuilder.DropColumn(
                name: "deleted_by_user_id",
                table: "FaultReports");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                table: "FaultReports");

            migrationBuilder.AlterColumn<string>(
                name: "username",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<string>(
                name: "qr_code_token",
                table: "Users",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "profile_img_url",
                table: "Users",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "phonenumber",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<string>(
                name: "password",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256);

            migrationBuilder.AlterColumn<string>(
                name: "normalized_username",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<string>(
                name: "normalized_email",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(254)",
                oldMaxLength: 254);

            migrationBuilder.AlterColumn<string>(
                name: "last_name",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(80)",
                oldMaxLength: 80);

            migrationBuilder.AlterColumn<string>(
                name: "first_name",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(80)",
                oldMaxLength: 80);

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(254)",
                oldMaxLength: 254);

            migrationBuilder.AlterColumn<string>(
                name: "adresa",
                table: "Users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments",
                column: "trainerAvailabilityID",
                unique: true,
                filter: "status = 'Zakazano'");

            migrationBuilder.CreateIndex(
                name: "IX_GymAccessLogs_userID",
                table: "GymAccessLogs",
                column: "userID");
        }
    }
}
