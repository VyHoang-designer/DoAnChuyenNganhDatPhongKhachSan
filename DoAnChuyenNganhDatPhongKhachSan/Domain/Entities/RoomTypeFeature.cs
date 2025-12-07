using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class RoomTypeFeature
    {
        public int RoomTypeId { get; set; }
        public int FeatureId { get; set; }
        public RoomType RoomType { get; set; }
        public Feature Feature { get; set; }
    }

}
