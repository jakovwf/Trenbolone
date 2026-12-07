using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TrenboloneAPI.Migrations
{
    /// <inheritdoc />
    public partial class GymSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "adresa",
                table: "Users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.CreateTable(
                name: "GymSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    Address = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    City = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    OpenTime = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    CloseTime = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    MapEmbedUrl = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GymSettings", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "GymSettings",
                columns: new[] { "Id", "Address", "City", "CloseTime", "Description", "Email", "MapEmbedUrl", "Name", "OpenTime", "Phone", "UpdatedAt" },
                values: new object[] { 1, "Aleksandra Medvedeva 4", "Nis 18000", "23:00", "Ozbiljna oprema, online clanarine i personalni treninzi na jednom mestu.", "info@trenbolone.rs", "https://www.openstreetmap.org/export/embed.html?bbox=21.889657974243164%2C43.330067339313366%2C21.894679069519047%2C43.332720740708204&layer=mapnik&marker=43.33139405450129%2C21.892168521881104", "Trenbolone Gym", "06:00", "+381 061 111 1111", new DateTime(2026, 6, 16, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GymSettings");

            migrationBuilder.AlterColumn<string>(
                name: "adresa",
                table: "Users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
