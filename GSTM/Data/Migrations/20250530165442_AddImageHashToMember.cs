using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GSTM.Migrations
{
    /// <inheritdoc />
    public partial class AddImageHashToMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageHash",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageHash",
                table: "Members");
        }
    }
}
