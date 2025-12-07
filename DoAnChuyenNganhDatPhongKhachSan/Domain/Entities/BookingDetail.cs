using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class BookingDetail
    {
        public int Id { get; set; }
        public int BookingOrderId { get; set; }
        public int RoomId { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }

        public decimal Price { get; set; }
        public int NumberOfNights { get; set; }
        public decimal TotalPrice { get; set; }

        public string? Note { get; set; }
        public BookingDetailStatus Status { get; set; } = BookingDetailStatus.PendingConfirmation;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        public BookingOrder BookingOrder { get; set; }
        public Room Room { get; set; }
    }

}
