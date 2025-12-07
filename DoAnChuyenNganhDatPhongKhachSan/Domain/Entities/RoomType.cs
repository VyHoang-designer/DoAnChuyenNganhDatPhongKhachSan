using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class RoomType
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int MaxGuests { get; set; }
        public decimal PricePerNight { get; set; }
        public string? ImageUrl { get; set; }
        public ICollection<Room> Rooms { get; set; }
        public ICollection<RoomTypeFacility> RoomFacilities { get; set; }
        public ICollection<RoomTypeFeature> RoomFeatures { get; set; }
        public ICollection<RatingReview> RatingReviews { get; set; } = new List<RatingReview>();
    }
}
