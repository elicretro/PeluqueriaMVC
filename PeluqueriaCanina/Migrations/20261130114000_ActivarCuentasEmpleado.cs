using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PeluqueriaCanina.Data;

#nullable disable

namespace PeluqueriaCanina.Migrations
{
    [DbContext(typeof(PeluqueriaContext))]
    [Migration("20261130114000_ActivarCuentasEmpleado")]
    public partial class ActivarCuentasEmpleado : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE [AspNetUsers] SET [IsActive] = 1 WHERE [TipoUsuario] = N'Empleado' AND [IsActive] = 0;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
