using Domain.Entities;

namespace Presentation.Models
{
    public class PaymentBookingViewModel
    {
        public int DetailId { get; set; }
        public BookingOrder Order { get; set; }
        public BookingDetail Detail { get; set; }
        public Room Room { get; set; }
        public User User { get; set; }

        // Ngày & thời gian
        public int TotalDays { get; set; }              // Tổng ngày đặt
        public int RemainingDays { get; set; }          // Ngày còn lại
        public int StayDaysCharged { get; set; }        // Số đêm sẽ tính tiền
        public bool IsExpired { get; set; }             // Đã hết hạn?

        // Giá
        public decimal AmountIfPayToday { get; set; }   // Tiền nếu thanh toán hôm nay
    }
}
