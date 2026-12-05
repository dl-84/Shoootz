using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shoootz.Store.Adapter.PostgreSQL.Migrations;

/// <inheritdoc />
public partial class MakeShotDistanceNullable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<double>(
            name: "Distance",
            table: "Shots",
            type: "double precision",
            nullable: true,
            oldClrType: typeof(double),
            oldType: "double precision"
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<double>(
            name: "Distance",
            table: "Shots",
            type: "double precision",
            nullable: false,
            defaultValue: 0.0,
            oldClrType: typeof(double),
            oldType: "double precision",
            oldNullable: true
        );
    }
}
