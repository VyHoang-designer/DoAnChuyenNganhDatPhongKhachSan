using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class BookingOrder
    {
        public int Id { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public int UserId { get; set; }
        public decimal TotalPrice { get; set; } // Tổng tất cả phòng
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string Status { get; set; } = "Chờ xác nhận";//Tổng trạng thái đơn
        public User User { get; set; }
        public ICollection<BookingDetail> BookingDetails { get; set; }
    }


}
