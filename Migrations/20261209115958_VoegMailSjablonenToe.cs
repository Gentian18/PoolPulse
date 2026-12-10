using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Zwemclub.Migrations
{
    /// <inheritdoc />
    public partial class VoegMailSjablonenToe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Mail",
                columns: new[] { "Id", "Body", "IsVerwijderd", "Naam", "Onderwerp" },
                values: new object[,]
                {
                    { 2, "Hallo {Voornaam},\n\nEr is een nieuwe wedstrijd toegevoegd.\nWedstrijd: {Wedstrijd}\nDatum: {Datum}\nLocatie: {Locatie}\nDeadline inschrijving: {Deadline}", false, "Nieuwe wedstrijd", "Nieuwe wedstrijd: {Wedstrijd}" },
                    { 3, "De inschrijving van {Zwemmer} is geannuleerd.\n\nWedstrijd: {Wedstrijd}\nReeks: {Reeks}\nDatum: {Datum}\nStartuur: {Startuur}\nReden: {Reden}", false, "Inschrijving geannuleerd", "Inschrijving geannuleerd: {Wedstrijd}" },
                    { 4, "Gebruik deze link om je wachtwoord opnieuw in te stellen. De link is één dag geldig.\n\n{ResetLink}", false, "Wachtwoord opnieuw instellen", "Wachtwoord opnieuw instellen" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Mail",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Mail",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Mail",
                keyColumn: "Id",
                keyValue: 4);
        }
    }
}
