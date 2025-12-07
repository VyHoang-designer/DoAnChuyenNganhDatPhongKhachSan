using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSiteSettingTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SiteTitle = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Introduction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GoogleMapUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MapEmbedHtml = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Phone1 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Phone2 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FacebookUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InstagramUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TwitterUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteSettings", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "SiteSettings",
                columns: new[] { "Id", "Address", "Email", "FacebookUrl", "GoogleMapUrl", "InstagramUrl", "Introduction", "MapEmbedHtml", "Phone1", "Phone2", "SiteTitle", "TwitterUrl", "UpdatedAt" },
                values: new object[] { 1, "173 Đ. Cổ Loa, Phường 2, Đà Lạt, Lâm Đồng, Việt Nam", "support@luxhotel.com", "http://www.facebook.com/hoang.vy.360576/", "https://www.google.com/maps?q=173+Đ.+Cổ+Loa,+Phường+2,+Đà+Lạt,+Lâm+Đồng,+Việt+Nam&output=embed", "https://instagram.com/", "Khách sạn Lux hotel là một trong những khách sạn được lựa chọn hàng đầu tại Việt Nam, với vị trí đắc địa, tiện nghi hiện đại và dịch vụ ưa thích phù hợp cho những người đi công tác cũng như du lịch nghỉ dưỡng.", "<iframe src=\"https://www.google.com/maps?q=173+Đ.+Cổ+Loa,+Phường+2,+Đà+Lạt,+Lâm+Đồng,+Việt+Nam&output=embed\" width=\"100%\" height=\"250\" style=\"border:0;\" allowfullscreen=\"\" loading=\"lazy\"></iframe>", "+84514115", "+84514115", "Lux Hotel", null, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiteSettings");
        }
    }
}
