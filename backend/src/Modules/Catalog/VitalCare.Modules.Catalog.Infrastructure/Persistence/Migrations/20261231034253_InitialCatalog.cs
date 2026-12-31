using System;
using Microsoft.EntityFrameworkCore.Migrations;
using VitalCare.Shared.Infrastructure.Persistence;

#nullable disable

namespace VitalCare.Modules.Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "catalog");

            migrationBuilder.CreateTable(
                name: "services",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_services", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_services_provider_id_name",
                schema: "catalog",
                table: "services",
                columns: new[] { "provider_id", "name" },
                unique: true);

            // VitalCare's services, with the texts of the public site. Inserted before the isolation is
            // enabled: a migration has no current provider, so the policy would reject them.
            var vitalCare = new Guid("5b0f6c0e-7d0a-4c53-9a53-0f2f4a1c9e11");
            migrationBuilder.InsertData(
                schema: "catalog",
                table: "services",
                columns: new[] { "id", "provider_id", "name", "description" },
                columnTypes: new[] { "uuid", "uuid", "character varying(100)", "character varying(500)" },
                values: new object[,]
                {
                    { new Guid("fa7602dd-e6c6-4d66-b065-dae066ad69e1"), vitalCare, "Cuidado a Domicilio", "Atención personalizada para pacientes y adultos mayores en la comodidad de su hogar." },
                    { new Guid("4ea43b09-e39e-44e4-ad47-a354c590d335"), vitalCare, "Asistencia Médica Básica", "Monitoreo de signos vitales, administración de medicamentos y acompañamiento diario." },
                    { new Guid("a1a2b904-6489-43ca-a096-b34d053ed40f"), vitalCare, "Apoyo en Actividades Diarias", "Ayuda con higiene personal, alimentación, movilidad y ejercicios físicos adaptados." },
                    { new Guid("eedbf720-a584-4d6d-9bd2-da86403e22fe"), vitalCare, "Compañía y Acompañamiento", "Brindamos compañía, apoyo emocional y recreación para mejorar la calidad de vida." },
                });

            migrationBuilder.EnableProviderIsolation("catalog", "services");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "services",
                schema: "catalog");
        }
    }
}
