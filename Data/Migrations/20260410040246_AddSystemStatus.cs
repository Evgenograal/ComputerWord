using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSystemStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MessageForClients",
                table: "SystemStatus");

            migrationBuilder.DropColumn(
                name: "MessageForEmployees",
                table: "SystemStatus");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "SystemStatus",
                newName: "EmployeeMessage");

            migrationBuilder.AddColumn<string>(
                name: "ClientMessage",
                table: "SystemStatus",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "SystemStatus",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Mode",
                table: "SystemStatus",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedByUserId",
                table: "SystemStatus",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SystemStatus_UpdatedByUserId",
                table: "SystemStatus",
                column: "UpdatedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_SystemStatus_Users_UpdatedByUserId",
                table: "SystemStatus",
                column: "UpdatedByUserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SystemStatus_Users_UpdatedByUserId",
                table: "SystemStatus");

            migrationBuilder.DropIndex(
                name: "IX_SystemStatus_UpdatedByUserId",
                table: "SystemStatus");

            migrationBuilder.DropColumn(
                name: "ClientMessage",
                table: "SystemStatus");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "SystemStatus");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "SystemStatus");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "SystemStatus");

            migrationBuilder.RenameColumn(
                name: "EmployeeMessage",
                table: "SystemStatus",
                newName: "Status");

            migrationBuilder.AddColumn<string>(
                name: "MessageForClients",
                table: "SystemStatus",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MessageForEmployees",
                table: "SystemStatus",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }
    }
}
