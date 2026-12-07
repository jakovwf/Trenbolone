using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddTrainingAndOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Products_productID",
                table: "OrderItems");

            migrationBuilder.AlterColumn<int>(
                name: "productID",
                table: "OrderItems",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "membershipID",
                table: "OrderItems",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TrainerAvailabilities",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    trainerProfileID = table.Column<int>(type: "integer", nullable: false),
                    start_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    end_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_available = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrainerAvailabilities", x => x.ID);
                    table.ForeignKey(
                        name: "FK_TrainerAvailabilities_TrainerProfiles_trainerProfileID",
                        column: x => x.trainerProfileID,
                        principalTable: "TrainerProfiles",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TrainingAppointments",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    trainerAvailabilityID = table.Column<int>(type: "integer", nullable: false),
                    userID = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cancelled_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrainingAppointments", x => x.ID);
                    table.ForeignKey(
                        name: "FK_TrainingAppointments_TrainerAvailabilities_trainerAvailabil~",
                        column: x => x.trainerAvailabilityID,
                        principalTable: "TrainerAvailabilities",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TrainingAppointments_Users_userID",
                        column: x => x.userID,
                        principalTable: "Users",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_membershipID",
                table: "OrderItems",
                column: "membershipID");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItems_ProductOrMembership",
                table: "OrderItems",
                sql: "(\"productID\" IS NOT NULL AND \"membershipID\" IS NULL) OR (\"productID\" IS NULL AND \"membershipID\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_TrainerAvailabilities_trainerProfileID",
                table: "TrainerAvailabilities",
                column: "trainerProfileID");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAppointments_trainerAvailabilityID",
                table: "TrainingAppointments",
                column: "trainerAvailabilityID");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAppointments_userID",
                table: "TrainingAppointments",
                column: "userID");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_Memberships_membershipID",
                table: "OrderItems",
                column: "membershipID",
                principalTable: "Memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_Products_productID",
                table: "OrderItems",
                column: "productID",
                principalTable: "Products",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Memberships_membershipID",
                table: "OrderItems");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Products_productID",
                table: "OrderItems");

            migrationBuilder.DropTable(
                name: "TrainingAppointments");

            migrationBuilder.DropTable(
                name: "TrainerAvailabilities");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_membershipID",
                table: "OrderItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItems_ProductOrMembership",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "membershipID",
                table: "OrderItems");

            migrationBuilder.AlterColumn<int>(
                name: "productID",
                table: "OrderItems",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_Products_productID",
                table: "OrderItems",
                column: "productID",
                principalTable: "Products",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
