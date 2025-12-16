using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DnDParker.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddHostName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HostName",
                table: "Games",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HostName",
                table: "Games");
        }
    }
}
