using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomTypeSeedMore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IconUrl",
                table: "Facilities",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Facilities",
                keyColumn: "Id",
                keyValue: 1,
                column: "IconUrl",
                value: "https://tse1.mm.bing.net/th/id/OIP.o0olEd3NKcmoQL9-oyt8bAHaHa?cb=12&rs=1&pid=ImgDetMain&o=7&rm=3");

            migrationBuilder.UpdateData(
                table: "Facilities",
                keyColumn: "Id",
                keyValue: 2,
                column: "IconUrl",
                value: "https://png.pngtree.com/png-clipart/20190924/original/pngtree-air-conditioner-icon-for-your-project-png-image_4817838.jpg");

            migrationBuilder.UpdateData(
                table: "Facilities",
                keyColumn: "Id",
                keyValue: 3,
                column: "IconUrl",
                value: "https://static.vecteezy.com/system/resources/previews/010/451/460/non_2x/tv-monitor-icon-isolated-on-white-background-free-vector.jpg");

            migrationBuilder.UpdateData(
                table: "Facilities",
                keyColumn: "Id",
                keyValue: 4,
                column: "IconUrl",
                value: "https://static.vecteezy.com/system/resources/previews/006/065/369/large_2x/gas-water-heater-color-icon-heating-water-home-boiler-isolated-illustration-vector.jpg");

            migrationBuilder.InsertData(
                table: "RoomFacilities",
                columns: new[] { "FacilityId", "RoomTypeId" },
                values: new object[,]
                {
                    { 3, 2 },
                    { 1, 3 },
                    { 2, 3 },
                    { 3, 3 },
                    { 4, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RoomFacilities",
                keyColumns: new[] { "FacilityId", "RoomTypeId" },
                keyValues: new object[] { 3, 2 });

            migrationBuilder.DeleteData(
                table: "RoomFacilities",
                keyColumns: new[] { "FacilityId", "RoomTypeId" },
                keyValues: new object[] { 1, 3 });

            migrationBuilder.DeleteData(
                table: "RoomFacilities",
                keyColumns: new[] { "FacilityId", "RoomTypeId" },
                keyValues: new object[] { 2, 3 });

            migrationBuilder.DeleteData(
                table: "RoomFacilities",
                keyColumns: new[] { "FacilityId", "RoomTypeId" },
                keyValues: new object[] { 3, 3 });

            migrationBuilder.DeleteData(
                table: "RoomFacilities",
                keyColumns: new[] { "FacilityId", "RoomTypeId" },
                keyValues: new object[] { 4, 3 });

            migrationBuilder.DropColumn(
                name: "IconUrl",
                table: "Facilities");
        }
    }
}
