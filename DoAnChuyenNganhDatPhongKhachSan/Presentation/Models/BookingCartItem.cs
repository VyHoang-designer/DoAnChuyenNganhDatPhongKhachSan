namespace Presentation.Models
{
    public class BookingCartItem
    {
        public int RoomId { get; set; }

        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int Guests { get; set; } = 1;
        public decimal PricePerNight { get; set; }

        public int Nights { get; set; }

        public decimal TotalPrice { get; set; }
        public string? RoomName { get; set; }
        public string? RoomTypeName { get; set; }
    }
}