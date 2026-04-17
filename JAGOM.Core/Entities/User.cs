using JAGOM.Core.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Core.Entities
{
    public class User : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.User;
        public int? BranchId { get; set; }

        // Navigation properties
        public virtual Branch? Branch { get; set; }
        public virtual ICollection<Member> RegisteredMembers { get; set; } = new List<Member>();
        public virtual ICollection<Attendance> MarkedAttendances { get; set; } = new List<Attendance>();
        public virtual ICollection<UsherSubmission> SubmittedUshers { get; set; } = new List<UsherSubmission>();
        public virtual ICollection<UsherSubmission> ApprovedUshers { get; set; } = new List<UsherSubmission>();
    }
}
