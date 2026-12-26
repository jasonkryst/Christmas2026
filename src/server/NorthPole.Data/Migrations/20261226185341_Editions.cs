using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NorthPole.Data.Migrations
{
    /// <inheritdoc />
    public partial class Editions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Edition",
                table: "games",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                // Every game recorded before editions existed was a Christmas party.
                defaultValue: "christmas");

            migrationBuilder.AddColumn<List<string>>(
                name: "Editions",
                table: "content",
                type: "text[]",
                nullable: false,
                // All content saved before editions existed is Christmas content. The seeder then
                // widens the built-in items that suit every edition (see DatabaseSeeder.UpgradeEditionsAsync).
                defaultValueSql: "'{christmas}'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Edition",
                table: "games");

            migrationBuilder.DropColumn(
                name: "Editions",
                table: "content");
        }
    }
}
