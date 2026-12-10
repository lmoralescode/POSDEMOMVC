using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSMVCDEMO.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCodigoProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoProveedor",
                table: "Proveedores",
                type: "TEXT",
                maxLength: 15,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proveedores_CodigoProveedor",
                table: "Proveedores",
                column: "CodigoProveedor",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proveedores_CodigoProveedor",
                table: "Proveedores");

            migrationBuilder.DropColumn(
                name: "CodigoProveedor",
                table: "Proveedores");
        }
    }
}
