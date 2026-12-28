using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeagueOfLegends.Database.Migrations
{
    /// <inheritdoc />
    public partial class Scrims : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Scrims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    CreationDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModificationDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    IdTeam = table.Column<int>(type: "int", nullable: false),
                    IdOpponent = table.Column<int>(type: "int", nullable: true),
                    DateHourBegin = table.Column<DateTime>(type: "datetime", nullable: false),
                    DateHourEnd = table.Column<DateTime>(type: "datetime", nullable: false),
                    Format = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Scrims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Scrims_Teams_IdOpponent",
                        column: x => x.IdOpponent,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Scrims_Teams_IdTeam",
                        column: x => x.IdTeam,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ScrimRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    CreationDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModificationDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    IdScrim = table.Column<int>(type: "int", nullable: false),
                    IdTeam = table.Column<int>(type: "int", nullable: false),
                    Refused = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrimRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScrimRequests_Scrims_IdScrim",
                        column: x => x.IdScrim,
                        principalTable: "Scrims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScrimRequests_Teams_IdTeam",
                        column: x => x.IdTeam,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScrimRequests_IdScrim_IdTeam",
                table: "ScrimRequests",
                columns: new[] { "IdScrim", "IdTeam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScrimRequests_IdTeam",
                table: "ScrimRequests",
                column: "IdTeam");

            migrationBuilder.CreateIndex(
                name: "IX_ScrimRequests_PublicId",
                table: "ScrimRequests",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Scrims_DateHourBegin",
                table: "Scrims",
                column: "DateHourBegin");

            migrationBuilder.CreateIndex(
                name: "IX_Scrims_IdOpponent",
                table: "Scrims",
                column: "IdOpponent");

            migrationBuilder.CreateIndex(
                name: "IX_Scrims_IdTeam",
                table: "Scrims",
                column: "IdTeam");

            migrationBuilder.CreateIndex(
                name: "IX_Scrims_PublicId",
                table: "Scrims",
                column: "PublicId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScrimRequests");

            migrationBuilder.DropTable(
                name: "Scrims");
        }
    }
}
