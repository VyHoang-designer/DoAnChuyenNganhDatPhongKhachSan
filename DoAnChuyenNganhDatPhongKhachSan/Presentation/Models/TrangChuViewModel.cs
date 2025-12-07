using Domain.Entities;

namespace Presentation.Models
{
    public class TrangChuViewModel
    {
        public List<RoomType> RoomTypes { get; set; } = new List<RoomType>();
        public TrangChuViewModel() { }
        public List<Facility> Facilities { get; set; }
        public List<RatingReview> Reviews { get; set; }

    }
}
