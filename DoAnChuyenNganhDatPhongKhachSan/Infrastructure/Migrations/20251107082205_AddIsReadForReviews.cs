using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIsReadForReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRead",
                table: "RatingReviews",
                type: "bit",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "RatingReviews",
                keyColumn: "Id",
                keyValue: 1,
                column: "IsRead",
                value: false);

            migrationBuilder.UpdateData(
                table: "RatingReviews",
                keyColumn: "Id",
                keyValue: 2,
                column: "IsRead",
                value: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsRead",
                table: "RatingReviews");
        }
    }
}
