using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Service.DTOs
{
    public class BranchPerformanceDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int TotalAttendance { get; set; }
        public decimal TotalTithe { get; set; }
        public decimal TotalOffering { get; set; }
        public decimal TotalSpecialSeed { get; set; }
        public decimal GrandTotal { get; set; }
        public int SubmissionCount { get; set; }
    }

    public class FinanceReportDto
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<BranchPerformanceDto> BranchPerformances { get; set; } = new();
        public decimal OverallTotal { get; set; }
        public int TotalSubmissions { get; set; }
    }
}
