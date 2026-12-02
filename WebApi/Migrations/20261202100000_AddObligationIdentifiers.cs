using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApi.Migrations
{
    /// <inheritdoc />
    public partial class AddObligationIdentifiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdentifierKind",
                table: "ObligationTypes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "IdentifierId",
                table: "OtherObligations",
                type: "VARCHAR(36)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentifierValue",
                table: "OtherObligations",
                type: "VARCHAR(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EmployeeOblIdentifiers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "VARCHAR(36)", nullable: false),
                    UserId = table.Column<string>(type: "VARCHAR(256)", nullable: false),
                    ObligationTypeId = table.Column<string>(type: "VARCHAR(36)", nullable: false),
                    Value = table.Column<string>(type: "VARCHAR(50)", maxLength: 50, nullable: false),
                    Label = table.Column<string>(type: "VARCHAR(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeOblIdentifiers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmpOblId_OblTypes",
                        column: x => x.ObligationTypeId,
                        principalTable: "ObligationTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmpOblId_Users",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OtherObl_IdentifierId",
                table: "OtherObligations",
                column: "IdentifierId");

            migrationBuilder.CreateIndex(
                name: "IX_EmpOblId_UserId",
                table: "EmployeeOblIdentifiers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_EmpOblId_TypeValue",
                table: "EmployeeOblIdentifiers",
                columns: new[] { "ObligationTypeId", "Value" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_OtherObl_EmpOblId",
                table: "OtherObligations",
                column: "IdentifierId",
                principalTable: "EmployeeOblIdentifiers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OtherObl_EmpOblId",
                table: "OtherObligations");

            migrationBuilder.DropTable(
                name: "EmployeeOblIdentifiers");

            migrationBuilder.DropIndex(
                name: "IX_OtherObl_IdentifierId",
                table: "OtherObligations");

            migrationBuilder.DropColumn(
                name: "IdentifierId",
                table: "OtherObligations");

            migrationBuilder.DropColumn(
                name: "IdentifierValue",
                table: "OtherObligations");

            migrationBuilder.DropColumn(
                name: "IdentifierKind",
                table: "ObligationTypes");
        }
    }
}
