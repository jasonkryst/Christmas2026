using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NorthPole.Data.Migrations
{
    /// <inheritdoc />
    public partial class RoomSnapshotsAndProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProfileId",
                table: "game_players",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "room_snapshots",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    State = table.Column<string>(type: "jsonb", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room_snapshots", x => x.Code);
                });

            migrationBuilder.CreateIndex(
                name: "IX_game_players_ProfileId",
                table: "game_players",
                column: "ProfileId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "room_snapshots");

            migrationBuilder.DropIndex(
                name: "IX_game_players_ProfileId",
                table: "game_players");

            migrationBuilder.DropColumn(
                name: "ProfileId",
                table: "game_players");
        }
    }
}
