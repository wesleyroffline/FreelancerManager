using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FreelancerManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClientUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Clients_Document_Unique",
                table: "Clients",
                column: "Document",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clients_Email_Unique",
                table: "Clients",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Clients_Document_Unique",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_Email_Unique",
                table: "Clients");
        }
    }
}
