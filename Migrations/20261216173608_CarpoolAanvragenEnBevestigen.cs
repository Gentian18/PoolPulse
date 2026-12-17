using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Zwemclub.Migrations
{
    /// <inheritdoc />
    public partial class CarpoolAanvragenEnBevestigen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateOnly>(
                name: "DatumBevestigd",
                table: "GebruikerCarpool",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.InsertData(
                table: "Mail",
                columns: new[] { "Id", "Body", "IsVerwijderd", "Naam", "Onderwerp" },
                values: new object[,]
                {
                    { 5, "{Aanvrager} vraagt {AantalPersonen} plaats(en) aan voor je carpool.\n\nWedstrijd: {Wedstrijd}\nVertrekplaats: {Vertrekplaats}\nVertrek: {Vertrek}\n\nBekijk de aanvraag op PoolPulse.", false, "Carpoolaanvraag ontvangen", "Nieuwe carpoolaanvraag: {Wedstrijd}" },
                    { 6, "Je aanvraag voor {AantalPersonen} plaats(en) is bevestigd.\n\nChauffeur: {Chauffeur}\nWedstrijd: {Wedstrijd}\nVertrekplaats: {Vertrekplaats}\nVertrek: {Vertrek}", false, "Carpoolaanvraag bevestigd", "Je carpoolaanvraag is bevestigd: {Wedstrijd}" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Mail",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Mail",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "DatumBevestigd",
                table: "GebruikerCarpool",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1),
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);
        }
    }
}
