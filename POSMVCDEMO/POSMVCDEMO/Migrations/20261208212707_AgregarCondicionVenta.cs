using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSMVCDEMO.Migrations
{
    public partial class AgregarCondicionVenta : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // La columna CondicionVenta ya fue agregada
            // durante el intento anterior de esta migración.
            // No modificar ClienteId.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CondicionVenta",
                table: "Ventas");
        }
    }
}