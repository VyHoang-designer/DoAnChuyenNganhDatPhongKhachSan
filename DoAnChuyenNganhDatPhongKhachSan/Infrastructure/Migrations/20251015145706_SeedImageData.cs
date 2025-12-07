using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedImageData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Facilities",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[,]
                {
                    { 3, "Tivi thông minh, giải trí đa phương tiện", "Tivi" },
                    { 4, "Máy sưởi giữ ấm", "Máy Sưởi" }
                });

            migrationBuilder.InsertData(
                table: "RoomImages",
                columns: new[] { "Id", "Caption", "ImageUrl", "RoomId" },
                values: new object[,]
                {
                    { 1, null, "https://cdn2.vietnambooking.com/wp-content/uploads/hotel_pro/hotel_327220/02bf1e1f9ddfb231a9634533b027f69a.jpg", 1 },
                    { 2, null, "https://image.made-in-china.com/2f0j00LydVeMaISwbh/Europe-Style-Italian-Luxury-5-Star-Hotel-Bedroom-Furniture-Set-Wooden-Suite-Furniture-with-Side-Table-Wardrobe.jpg", 2 },
                    { 3, null, "https://hotelsareamazing.com/wp-content/uploads/2021/06/InterContinental-Zhuhai-Zhuhai-China-36.jpg", 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Facilities",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Facilities",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "RoomImages",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "RoomImages",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "RoomImages",
                keyColumn: "Id",
                keyValue: 3);
        }
    }
}
