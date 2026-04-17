using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Core.Entities
{
    public class Member : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public int BranchId { get; set; }
        public int RegisteredBy { get; set; }

        // Navigation properties
        public virtual Branch? Branch { get; set; }
        public virtual User? Registrar { get; set; }
        public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    }
}
