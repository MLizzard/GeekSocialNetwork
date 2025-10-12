using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FandomSocialNetwork.API.Migrations
{
    /// <inheritdoc />
    public partial class CommunitySlugUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Communities_Slug",
                table: "Communities",
                column: "Slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Communities_Slug",
                table: "Communities");
        }
    }
}
