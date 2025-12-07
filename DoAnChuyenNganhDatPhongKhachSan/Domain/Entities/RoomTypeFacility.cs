using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class RoomTypeFacility
    {
        public int RoomTypeId { get; set; }
        public int FacilityId { get; set; }
        public RoomType RoomType { get; set; }
        public Facility Facility { get; set; }
    }

}
