using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AIFA.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoDataFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDemo",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDemo",
                table: "Courses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDemo",
                table: "Feedbacks",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "IsDemo", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "IsDemo", table: "Courses");
            migrationBuilder.DropColumn(name: "IsDemo", table: "Feedbacks");
        }
    }
}
