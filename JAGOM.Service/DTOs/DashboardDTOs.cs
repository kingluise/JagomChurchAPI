using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Service.DTOs
{
    public class DashboardSummaryDto
    {
        public int TotalMembers { get; set; }
        public int TodaysAttendance { get; set; }
        public int TotalBranches { get; set; }
        public int PendingFinanceApprovals { get; set; }
    }
}
