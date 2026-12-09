using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineCourses.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLessonFreePreview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFreePreview",
                table: "Lessons",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsFreePreview",
                table: "Lessons");
        }
    }
}
