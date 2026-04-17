using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Core.Entities
{
    public class Attendance : BaseEntity
    {
        public int MemberId { get; set; }
        public int BranchId { get; set; }
        public DateTime Date { get; set; }
        public int MarkedBy { get; set; }

        // Navigation properties
        public virtual Member? Member { get; set; }
        public virtual Branch? Branch { get; set; }
        public virtual User? Marker { get; set; }
    }
}
