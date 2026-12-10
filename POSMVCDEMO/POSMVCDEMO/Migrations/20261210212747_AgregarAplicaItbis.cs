
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSMVCDEMO.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAplicaItbis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AplicaItbis",
                table: "Ventas",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AplicaItbis",
                table: "Compras",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            // Conserva la configuración de ITBIS de las ventas anteriores.
            migrationBuilder.Sql(
                "UPDATE Ventas SET AplicaItbis = CASE WHEN COALESCE(PorcentajeItbis, 0) > 0 THEN 1 ELSE 0 END;");

            // Conserva la configuración de ITBIS de las compras anteriores.
            migrationBuilder.Sql(
                "UPDATE Compras SET AplicaItbis = CASE WHEN COALESCE(PorcentajeItbis, 0) > 0 THEN 1 ELSE 0 END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AplicaItbis",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "AplicaItbis",
                table: "Compras");
        }
    }
}
