using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PeluqueriaCanina.Data;

#nullable disable

namespace PeluqueriaCanina.Migrations
{
    [DbContext(typeof(PeluqueriaContext))]
    [Migration("20261130111000_PuestoComoEnum")]
    public partial class PuestoComoEnum : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM [Personas]
                    WHERE [Puesto] IS NOT NULL
                      AND UPPER(LTRIM(RTRIM([Puesto]))) NOT IN (
                          N'PELUQUERO', N'BAÑADOR', N'BANADOR', N'RECEPCIONISTA', N'VETERINARIO',
                          N'0', N'1', N'2', N'3'
                      )
                )
                BEGIN
                    THROW 51000, 'No se puede convertir Personas.Puesto: hay valores que no corresponden a TipoPuesto.', 1;
                END;

                UPDATE [Personas]
                SET [Puesto] = CASE UPPER(LTRIM(RTRIM([Puesto])))
                    WHEN N'PELUQUERO' THEN N'0'
                    WHEN N'BAÑADOR' THEN N'1'
                    WHEN N'BANADOR' THEN N'1'
                    WHEN N'RECEPCIONISTA' THEN N'2'
                    WHEN N'VETERINARIO' THEN N'3'
                    WHEN N'0' THEN N'0'
                    WHEN N'1' THEN N'1'
                    WHEN N'2' THEN N'2'
                    WHEN N'3' THEN N'3'
                END
                WHERE [Puesto] IS NOT NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "Puesto",
                table: "Personas",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM [Personas]
                    WHERE [Puesto] IS NOT NULL
                      AND [Puesto] NOT IN (0, 1, 2, 3)
                )
                BEGIN
                    THROW 51001, 'No se puede revertir Personas.Puesto: hay valores fuera de TipoPuesto.', 1;
                END;

                UPDATE [Personas]
                SET [Puesto] = CASE [Puesto]
                    WHEN 0 THEN N'Peluquero'
                    WHEN 1 THEN N'Bañador'
                    WHEN 2 THEN N'Recepcionista'
                    WHEN 3 THEN N'Veterinario'
                END
                WHERE [Puesto] IS NOT NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Puesto",
                table: "Personas",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
