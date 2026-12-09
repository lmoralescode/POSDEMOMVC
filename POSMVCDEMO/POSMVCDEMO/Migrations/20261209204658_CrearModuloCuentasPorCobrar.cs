using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSMVCDEMO.Migrations
{
    /// <inheritdoc />
    public partial class CrearModuloCuentasPorCobrar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AbonosVenta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VentaId = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaAbono = table.Column<DateTime>(type: "TEXT", nullable: false),
                    NumeroRecibo = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Monto = table.Column<decimal>(type: "TEXT", nullable: false),
                    MetodoPago = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Observacion = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbonosVenta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AbonosVenta_Ventas_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Ventas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AbonosVenta_NumeroRecibo",
                table: "AbonosVenta",
                column: "NumeroRecibo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AbonosVenta_VentaId",
                table: "AbonosVenta",
                column: "VentaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AbonosVenta");
        }
    }
}
