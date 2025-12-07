using Domain.Entities;

namespace Presentation.Models
{
    public class BookingViewModel
    {
        // ===== SINGLE ROOM =====
        public Room? Room { get; set; }
        public User? User { get; set; }

        // ===== BOOKING INFO =====
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int Guests { get; set; } = 1;
        public string? Note { get; set; }

        // ===== CALCULATED =====
        public int Nights { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal PricePerNight { get; set; }

        // ===== MULTI-ROOM (Invoice) =====
        public BookingOrder? BookingOrder { get; set; }
        public ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();

        // ===== CART ITEM PROPERTIES ===== (Thêm cho cart)
        public int RoomId { get; set; }
        public string? RoomName { get; set; }
        public string? RoomTypeName { get; set; }

        // ===== CART COLLECTION =====
        public List<BookingViewModel> CartItems { get; set; } = new();
        public List<Facility> Facilities { get; set; } = new();


        // ===== HELPERS =====
        public bool HasBookings => BookingDetails?.Any() ?? false;
        public int TotalRooms => BookingDetails?.Count ?? 0;
        public decimal TotalBookingPrice => BookingDetails?.Sum(d => d.TotalPrice) ?? TotalPrice;
        public decimal CartTotalPrice => CartItems.Sum(x => x.TotalPrice);
        public int CartTotalRooms => CartItems.Count;
    }
}
