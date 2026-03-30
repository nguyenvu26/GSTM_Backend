using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GSTM.Migrations
{
    /// <inheritdoc />
    public partial class AddSubtaskAndTaskEnhancements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_Members_AssignedMemberId",
                table: "Tasks");

            migrationBuilder.AddColumn<string>(
                name: "Attachments",
                table: "Tasks",
                type: "nvarchar(max)",
                nullable: true,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "Tasks",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "ReviewerId",
                table: "Tasks",
                type: "nvarchar(12)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TaskType",
                table: "Tasks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedDate",
                table: "Tasks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Subtasks",
                columns: table => new
                {
                    SubtaskId = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    TaskId = table.Column<string>(type: "nvarchar(12)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Attachments = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AssignedMemberId = table.Column<string>(type: "nvarchar(12)", nullable: true),
                    ReviewerId = table.Column<string>(type: "nvarchar(12)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subtasks", x => x.SubtaskId);
                    table.ForeignKey(
                        name: "FK_Subtasks_Members_AssignedMemberId",
                        column: x => x.AssignedMemberId,
                        principalTable: "Members",
                        principalColumn: "MemberId");
                    table.ForeignKey(
                        name: "FK_Subtasks_Members_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "Members",
                        principalColumn: "MemberId");
                    table.ForeignKey(
                        name: "FK_Subtasks_Tasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "Tasks",
                        principalColumn: "TaskId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_ReviewerId",
                table: "Tasks",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_Subtasks_AssignedMemberId",
                table: "Subtasks",
                column: "AssignedMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Subtasks_ReviewerId",
                table: "Subtasks",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_Subtasks_TaskId",
                table: "Subtasks",
                column: "TaskId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_Members_AssignedMemberId",
                table: "Tasks",
                column: "AssignedMemberId",
                principalTable: "Members",
                principalColumn: "MemberId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_Members_ReviewerId",
                table: "Tasks",
                column: "ReviewerId",
                principalTable: "Members",
                principalColumn: "MemberId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_Members_AssignedMemberId",
                table: "Tasks");

            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_Members_ReviewerId",
                table: "Tasks");

            migrationBuilder.DropTable(
                name: "Subtasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_ReviewerId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Attachments",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ReviewerId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "TaskType",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "UpdatedDate",
                table: "Tasks");

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_Members_AssignedMemberId",
                table: "Tasks",
                column: "AssignedMemberId",
                principalTable: "Members",
                principalColumn: "MemberId",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
