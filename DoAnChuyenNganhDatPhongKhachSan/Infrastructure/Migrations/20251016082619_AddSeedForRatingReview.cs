using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSeedForRatingReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "RatingReviews",
                columns: new[] { "Id", "Comment", "CreatedAt", "RoomTypeId", "Stars", "UserId" },
                values: new object[,]
                {
                    { 1, "Phòng rất sạch sẽ, giá hợp lý.", new DateTime(2025, 10, 14, 8, 26, 18, 174, DateTimeKind.Utc).AddTicks(5109), 1, 5, 1 },
                    { 2, "Phòng đẹp, tiện nghi, hơi ồn chút.", new DateTime(2025, 10, 15, 8, 26, 18, 174, DateTimeKind.Utc).AddTicks(5592), 2, 4, 2 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RatingReviews",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "RatingReviews",
                keyColumn: "Id",
                keyValue: 2);
        }
    }
}
