using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomTypeSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Features",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[,]
                {
                    { 3, "Hồ bơi ngoài trời", "Hồ Bơi" },
                    { 4, "Nấu nướng thả ga", "Phòng bếp" }
                });

            migrationBuilder.InsertData(
                table: "RoomFeatures",
                columns: new[] { "FeatureId", "RoomTypeId" },
                values: new object[,]
                {
                    { 2, 1 },
                    { 2, 2 },
                    { 1, 3 },
                    { 4, 2 },
                    { 3, 3 },
                    { 4, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RoomFeatures",
                keyColumns: new[] { "FeatureId", "RoomTypeId" },
                keyValues: new object[] { 2, 1 });

            migrationBuilder.DeleteData(
                table: "RoomFeatures",
                keyColumns: new[] { "FeatureId", "RoomTypeId" },
                keyValues: new object[] { 2, 2 });

            migrationBuilder.DeleteData(
                table: "RoomFeatures",
                keyColumns: new[] { "FeatureId", "RoomTypeId" },
                keyValues: new object[] { 4, 2 });

            migrationBuilder.DeleteData(
                table: "RoomFeatures",
                keyColumns: new[] { "FeatureId", "RoomTypeId" },
                keyValues: new object[] { 1, 3 });

            migrationBuilder.DeleteData(
                table: "RoomFeatures",
                keyColumns: new[] { "FeatureId", "RoomTypeId" },
                keyValues: new object[] { 3, 3 });

            migrationBuilder.DeleteData(
                table: "RoomFeatures",
                keyColumns: new[] { "FeatureId", "RoomTypeId" },
                keyValues: new object[] { 4, 3 });

            migrationBuilder.DeleteData(
                table: "Features",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Features",
                keyColumn: "Id",
                keyValue: 4);
        }
    }
}
