using Domain.Entities;

namespace Presentation.Models
{
    public class RoomViewModel
    {
        public List<Facility> Facilities { get; set; }
        public List<Room> Rooms { get; set; }
        public List<RoomImage> RoomImages { get; set; }
        public List<RoomType> RoomTypes { get; set; }
        public List<int> SelectedFacilityIds { get; set; }= new List<int>();
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public int Guests { get; set; } = 1;
        public string? RoomName { get; set; } 
        public string? RoomStatus { get; set; }
        public HashSet<int> UnavailableRoomIds { get; set; } = new();
        public bool SearchHasDates => CheckIn.HasValue && CheckOut.HasValue && CheckIn.Value.Date < CheckOut.Value.Date;

        public bool HasCartItems { get; internal set; }

        // 💡 Helper methods
        public int GetNights() => SearchHasDates
            ? (int)(CheckOut!.Value.Date - CheckIn!.Value.Date).TotalDays
            : 0;
        public decimal GetTotalPrice(decimal pricePerNight) =>
           pricePerNight * GetNights();
        public bool IsRoomAvailable(int roomId) =>
            !UnavailableRoomIds.Contains(roomId);

    }
}
