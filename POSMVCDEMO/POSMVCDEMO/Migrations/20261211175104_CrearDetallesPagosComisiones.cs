using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSMVCDEMO.Migrations
{
    /// <inheritdoc />
    public partial class CrearDetallesPagosComisiones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DetallesPagosComisiones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PagoComisionId = table.Column<int>(type: "INTEGER", nullable: false),
                    ComisionVendedorId = table.Column<int>(type: "INTEGER", nullable: false),
                    MontoAplicado = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DetallesPagosComisiones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DetallesPagosComisiones_ComisionesVendedores_ComisionVendedorId",
                        column: x => x.ComisionVendedorId,
                        principalTable: "ComisionesVendedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DetallesPagosComisiones_PagosComisiones_PagoComisionId",
                        column: x => x.PagoComisionId,
                        principalTable: "PagosComisiones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DetallesPagosComisiones_ComisionVendedorId",
                table: "DetallesPagosComisiones",
                column: "ComisionVendedorId");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesPagosComisiones_PagoComisionId",
                table: "DetallesPagosComisiones",
                column: "PagoComisionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DetallesPagosComisiones");
        }
    }
}
