using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VitalCare.Modules.Providers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RegisterVitalCare : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "providers",
                table: "providers",
                columns: new[] { "id", "name", "status", "created_at" },
                columnTypes: new[] { "uuid", "character varying(200)", "character varying(20)", "timestamp with time zone" },
                values: new object[]
                {
                    new Guid("5b0f6c0e-7d0a-4c53-9a53-0f2f4a1c9e11"),
                    "VitalCare",
                    "Active",
                    new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero),
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "providers",
                table: "providers",
                keyColumn: "id",
                keyColumnType: "uuid",
                keyValue: new Guid("5b0f6c0e-7d0a-4c53-9a53-0f2f4a1c9e11"));
        }
    }
}
