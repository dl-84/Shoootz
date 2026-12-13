using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Shoootz.Store.Adapter.PostgreSQL.Migrations;

/// <inheritdoc />
public partial class _20261213105942_AddCompetitions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Shots_ShotInfos_ShotInfoMenuId", table: "Shots");

        migrationBuilder.DropTable(name: "ShotInfos");

        migrationBuilder.DropIndex(name: "IX_Shots_ShotInfoMenuId", table: "Shots");

        migrationBuilder.DropColumn(name: "ShotInfoMenuId", table: "Shots");

        migrationBuilder.AddColumn<int>(name: "CompetitionId", table: "Shots", type: "integer", nullable: true);

        migrationBuilder.CreateTable(
            name: "Competitions",
            columns: table => new
            {
                Id = table
                    .Column<int>(type: "integer", nullable: false)
                    .Annotation(
                        "Npgsql:ValueGenerationStrategy",
                        NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                    ),
                Competition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Discipline = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Competitions", x => x.Id);
            }
        );

        migrationBuilder.CreateIndex(name: "IX_Shots_CompetitionId", table: "Shots", column: "CompetitionId");

        migrationBuilder.CreateIndex(
            name: "IX_Competitions_Competition_Discipline",
            table: "Competitions",
            columns: new[] { "Competition", "Discipline" },
            unique: true
        );

        migrationBuilder.AddForeignKey(
            name: "FK_Shots_Competitions_CompetitionId",
            table: "Shots",
            column: "CompetitionId",
            principalTable: "Competitions",
            principalColumn: "Id"
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Shots_Competitions_CompetitionId", table: "Shots");

        migrationBuilder.DropTable(name: "Competitions");

        migrationBuilder.DropIndex(name: "IX_Shots_CompetitionId", table: "Shots");

        migrationBuilder.DropColumn(name: "CompetitionId", table: "Shots");

        migrationBuilder.AddColumn<string>(
            name: "ShotInfoMenuId",
            table: "Shots",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true
        );

        migrationBuilder.CreateTable(
            name: "ShotInfos",
            columns: table => new
            {
                MenuId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                MenuItemName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                MenuPointName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShotInfos", x => x.MenuId);
            }
        );

        migrationBuilder.CreateIndex(name: "IX_Shots_ShotInfoMenuId", table: "Shots", column: "ShotInfoMenuId");

        migrationBuilder.AddForeignKey(
            name: "FK_Shots_ShotInfos_ShotInfoMenuId",
            table: "Shots",
            column: "ShotInfoMenuId",
            principalTable: "ShotInfos",
            principalColumn: "MenuId"
        );
    }
}
