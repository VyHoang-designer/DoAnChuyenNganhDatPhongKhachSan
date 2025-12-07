using System;

namespace Domain.Entities
{
    // Lưu duy nhất 1 record chứa toàn bộ thiết lập website
    public class SiteSetting
    {
        public int Id { get; set; }

        // Thiết lập chung
        public string? SiteTitle { get; set; }          // Tiêu đề website
        public string? Introduction { get; set; }       // Mô tả/giới thiệu tổng quan

        // Liên hệ
        public string? Address { get; set; }
        public string? GoogleMapUrl { get; set; }       // Link Google Maps
        public string? MapEmbedHtml { get; set; }       // Optional iframe embed (nếu muốn lưu raw iframe)
        public string? Phone1 { get; set; }
        public string? Phone2 { get; set; }
        public string? Email { get; set; }

        // Mạng xã hội
        public string? FacebookUrl { get; set; }
        public string? InstagramUrl { get; set; }
        public string? TwitterUrl { get; set; }

        // Thời điểm cập nhật
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}