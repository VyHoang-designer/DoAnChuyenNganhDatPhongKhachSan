using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class RatingReview
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int RoomTypeId { get; set; }
        public int Stars { get; set; }
        public string? Comment { get; set; }
        public bool? IsRead { get; set; }=false;
        public DateTime CreatedAt { get; set; }
        public User User { get; set; }
        public RoomType RoomType { get; set; }
    }

}
