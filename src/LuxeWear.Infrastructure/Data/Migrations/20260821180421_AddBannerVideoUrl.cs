using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LuxeWear.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBannerVideoUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VideoUrl",
                table: "Banners",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VideoUrl",
                table: "Banners");
        }
    }
}
