using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shoootz.Store.Adapter.PostgreSQL.Migrations;

/// <inheritdoc />
public partial class AddShotPosition : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "X", table: "Shots", type: "integer", nullable: false, defaultValue: 0);

        migrationBuilder.AddColumn<int>(name: "Y", table: "Shots", type: "integer", nullable: false, defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "X", table: "Shots");

        migrationBuilder.DropColumn(name: "Y", table: "Shots");
    }
}
