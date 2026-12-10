using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shoootz.Store.Adapter.PostgreSQL.Migrations;

/// <inheritdoc />
public partial class AddShooterUniqueName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Shooters_Firstname_Lastname_Birthyear",
            table: "Shooters",
            columns: new[] { "Firstname", "Lastname", "Birthyear" },
            unique: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Shooters_Firstname_Lastname_Birthyear", table: "Shooters");
    }
}
