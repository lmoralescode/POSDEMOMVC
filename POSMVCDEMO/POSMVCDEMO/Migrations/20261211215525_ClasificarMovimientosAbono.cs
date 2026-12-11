using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSMVCDEMO.Migrations
{
    /// <inheritdoc />
    public partial class ClasificarMovimientosAbono : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TipoMovimiento",
                table: "AbonosVenta",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Abono");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TipoMovimiento",
                table: "AbonosVenta");
        }
    }
}
