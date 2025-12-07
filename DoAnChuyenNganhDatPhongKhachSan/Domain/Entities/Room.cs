using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Room
    {
        public int Id { get; set; }
        public int RoomTypeId { get; set; }
        public string Name { get; set; } = string.Empty;
        //Impossable to have more than 1 booking for a room at the same time
        public string Status { get; set; } = "Trống"; // "Trống" | "Đã đặt"
        public RoomType RoomType { get; set; }
        public ICollection<RoomImage> RoomImages { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
