using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GSTM.Migrations
{
    /// <inheritdoc />
    public partial class AddIsDocumentRequiredForSubtaskTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDocumentRequired",
                table: "Subtasks",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDocumentRequired",
                table: "Subtasks");
        }
    }
}
