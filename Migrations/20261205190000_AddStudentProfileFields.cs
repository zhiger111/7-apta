using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusIdentity.Migrations;

public partial class AddStudentProfileFields : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Specialty", table: "AspNetUsers", type: "TEXT", maxLength: 100, nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>(name: "PhotoPath", table: "AspNetUsers", type: "TEXT", maxLength: 260, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Specialty", table: "AspNetUsers");
        migrationBuilder.DropColumn(name: "PhotoPath", table: "AspNetUsers");
    }
}
