using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shoootz.Store.Adapter.PostgreSQL.Migrations;

/// <inheritdoc />
public partial class AddShotIntegrity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<DateTime>(
            name: "ShotDateTime",
            table: "Shots",
            type: "timestamp without time zone",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "timestamp with time zone"
        );

        migrationBuilder.AddColumn<bool>(
            name: "IsEdited",
            table: "Shots",
            type: "boolean",
            nullable: false,
            defaultValue: false
        );

        migrationBuilder.AddColumn<int>(
            name: "Source",
            table: "Shots",
            type: "integer",
            nullable: false,
            defaultValue: 1
        );

        migrationBuilder.CreateTable(
            name: "ShotChecksums",
            columns: table => new
            {
                ShotId = table.Column<int>(type: "integer", nullable: false),
                Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShotChecksums", x => x.ShotId);
            }
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ShotChecksums");

        migrationBuilder.DropColumn(name: "IsEdited", table: "Shots");

        migrationBuilder.DropColumn(name: "Source", table: "Shots");

        migrationBuilder.AlterColumn<DateTime>(
            name: "ShotDateTime",
            table: "Shots",
            type: "timestamp with time zone",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "timestamp without time zone"
        );
    }
}
