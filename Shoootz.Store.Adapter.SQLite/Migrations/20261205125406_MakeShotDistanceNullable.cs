using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shoootz.Store.Adapter.SQLite.Migrations;

/// <inheritdoc />
public partial class MakeShotDistanceNullable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<double>(
            name: "Distance",
            table: "Shots",
            type: "REAL",
            nullable: true,
            oldClrType: typeof(double),
            oldType: "REAL"
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<double>(
            name: "Distance",
            table: "Shots",
            type: "REAL",
            nullable: false,
            defaultValue: 0.0,
            oldClrType: typeof(double),
            oldType: "REAL",
            oldNullable: true
        );
    }
}
