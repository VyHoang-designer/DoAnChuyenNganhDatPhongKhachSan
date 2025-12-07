using System;
using System.Collections.Generic;

namespace Domain.Entities
{
    public class User
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime? Birthday { get; set; }
        public string? ProvinceCode { get; set; }
        public string? Address { get; set; }
        public string? Password { get; set; }

        public string Role { get; set; } = "Customer"; // "Customer" | "Admin"

        public string? ImageUrl { get; set; }

        public DateTime? CreatRegisterDay { get; set; }
        public DateTime? UpdatedAt { get; set; }
        // Trạng thái tài khoản
        // Ví dụ: "Hoạt động", "Khóa", "Đã xóa", ...
        public string Status { get; set; } = "Hoạt động";

        public ICollection<BookingOrder> BookingOrders { get; set; }
    }
}
