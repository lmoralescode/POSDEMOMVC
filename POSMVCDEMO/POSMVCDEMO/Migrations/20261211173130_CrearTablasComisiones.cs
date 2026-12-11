using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSMVCDEMO.Migrations
{
    /// <inheritdoc />
    public partial class CrearTablasComisiones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ComisionesVendedores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VendedorId = table.Column<int>(type: "INTEGER", nullable: false),
                    VentaId = table.Column<int>(type: "INTEGER", nullable: false),
                    AbonoVentaId = table.Column<int>(type: "INTEGER", nullable: true),
                    FechaGeneracion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MontoCobrado = table.Column<decimal>(type: "TEXT", nullable: false),
                    MontoSinItbis = table.Column<decimal>(type: "TEXT", nullable: false),
                    CostoProporcional = table.Column<decimal>(type: "TEXT", nullable: false),
                    GananciaComisionable = table.Column<decimal>(type: "TEXT", nullable: false),
                    PorcentajeAplicado = table.Column<decimal>(type: "TEXT", nullable: false),
                    MontoComision = table.Column<decimal>(type: "TEXT", nullable: false),
                    Estado = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComisionesVendedores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComisionesVendedores_AbonosVenta_AbonoVentaId",
                        column: x => x.AbonoVentaId,
                        principalTable: "AbonosVenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionesVendedores_Vendedores_VendedorId",
                        column: x => x.VendedorId,
                        principalTable: "Vendedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionesVendedores_Ventas_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Ventas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagosComisiones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VendedorId = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaPago = table.Column<DateTime>(type: "TEXT", nullable: false),
                    NumeroRecibo = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Monto = table.Column<decimal>(type: "TEXT", nullable: false),
                    MetodoPago = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Observacion = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosComisiones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagosComisiones_Vendedores_VendedorId",
                        column: x => x.VendedorId,
                        principalTable: "Vendedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComisionesVendedores_AbonoVentaId",
                table: "ComisionesVendedores",
                column: "AbonoVentaId",
                unique: true,
                filter: "\"AbonoVentaId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionesVendedores_VendedorId",
                table: "ComisionesVendedores",
                column: "VendedorId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionesVendedores_VentaId",
                table: "ComisionesVendedores",
                column: "VentaId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosComisiones_NumeroRecibo",
                table: "PagosComisiones",
                column: "NumeroRecibo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagosComisiones_VendedorId",
                table: "PagosComisiones",
                column: "VendedorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ComisionesVendedores");

            migrationBuilder.DropTable(
                name: "PagosComisiones");
        }
    }
}
