using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ScrapGo.Core.Modules.QuickbaseEngine.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordWrites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "record_writes",
                schema: "quickbase",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    scope = table.Column<string>(type: "text", nullable: false),
                    idempotency_key = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    response_json = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_record_writes", x => x.id);
                    table.CheckConstraint("ck_record_writes_status", "status IN ('Pending', 'Completed')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_record_writes_created_at",
                schema: "quickbase",
                table: "record_writes",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ux_record_writes_scope_idempotency_key",
                schema: "quickbase",
                table: "record_writes",
                columns: new[] { "scope", "idempotency_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "record_writes",
                schema: "quickbase");
        }
    }
}
