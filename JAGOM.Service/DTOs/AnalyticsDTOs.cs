using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Service.DTOs
{
    public class AttendanceTrendDto
    {
        public string Period { get; set; } = string.Empty; // "Week", "Month", "Quarter", "Year"
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<AttendanceDataPoint> Data { get; set; } = new();
    }

    public class AttendanceDataPoint
    {
        public string Label { get; set; } = string.Empty; // e.g., "Week 1", "Jan 2024"
        public int TotalAttendance { get; set; }
        public int AverageAttendance { get; set; }
        public int ServiceCount { get; set; }
    }

    public class FinancialAnalyticsDto
    {
        public string PeriodType { get; set; } = string.Empty; // "Monthly", "Quarterly", "Yearly", "Custom"
        public List<FinancialDataPoint> Data { get; set; } = new();
        public BranchPerformanceSummary BranchSummary { get; set; } = new();
    }

    public class FinancialDataPoint
    {
        public string Period { get; set; } = string.Empty;
        public decimal Tithe { get; set; }
        public decimal Offering { get; set; }
        public decimal SpecialSeed { get; set; }
        public decimal Total { get; set; }
        public int Attendance { get; set; }
    }

    public class BranchPerformanceSummary
    {
        public List<BranchPerformanceRating> Branches { get; set; } = new();
        public string TopPerformingBranch { get; set; } = string.Empty;
        public decimal OverallTotal { get; set; }
    }

    public class BranchPerformanceRating
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public decimal TotalGiving { get; set; }
        public int TotalAttendance { get; set; }
        public decimal AveragePerService { get; set; }
        public int Rating { get; set; } // 1-5 stars
        public string Trend { get; set; } = string.Empty; // "Up", "Down", "Stable"
        public double PercentageChange { get; set; }
    }

    // ============================================
    // NEW FINANCE ANALYTICS DTOs
    // ============================================

    public class FinanceTrendDto
    {
        public string PeriodType { get; set; } = string.Empty; // "weekly", "monthly", "quarterly", "yearly"
        public List<FinanceTrendDataPoint> Data { get; set; } = new();
        public SummaryTotals Summary { get; set; } = new();
    }

    public class FinanceTrendDataPoint
    {
        public string Period { get; set; } = string.Empty; // e.g., "Week 1", "Jan 2024", "Q1 2024"
        public decimal Tithe { get; set; }
        public decimal Offering { get; set; }
        public decimal SpecialSeed { get; set; }
        public decimal Total { get; set; }
    }

    public class SummaryTotals
    {
        public decimal TotalTithe { get; set; }
        public decimal TotalOffering { get; set; }
        public decimal TotalSpecialSeed { get; set; }
        public decimal GrandTotal { get; set; }
    }

    public class BranchFinanceComparisonDto
    {
        public string PeriodType { get; set; } = string.Empty; // "weekly", "monthly", "quarterly", "yearly"
        public List<BranchFinanceData> Branches { get; set; } = new();
        public BranchFinanceData? TopBranch { get; set; }
    }

    public class BranchFinanceData
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public decimal TotalGiving { get; set; }
        public decimal Tithe { get; set; }
        public decimal Offering { get; set; }
        public decimal SpecialSeed { get; set; }
        public int SubmissionCount { get; set; }
        public double PercentageOfTotal { get; set; } // Percentage of total giving across all branches
    }

    public class FinancePerformanceRatingDto
    {
        public List<BranchRating> BranchRatings { get; set; } = new();
        public string TopPerformingBranch { get; set; } = string.Empty;
        public decimal OverallTotal { get; set; }
        public string Recommendation { get; set; } = string.Empty;
    }

    public class BranchRating
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public decimal TotalGiving { get; set; }
        public int Stars { get; set; } // 1-5 stars
        public string Trend { get; set; } = string.Empty; // "Up", "Down", "Stable"
        public double PercentageChange { get; set; }
    }

    // ============================================
    // EXISTING DTOS (Keep these as they are)
    // ============================================

    public class BulkMessageDto
    {
        public string Type { get; set; } = string.Empty; // "SMS" or "Email"
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public List<int> BranchIds { get; set; } = new(); // Empty = all branches
        public List<int> MemberIds { get; set; } = new(); // Empty = all members
    }

    public class BulkMessageResultDto
    {
        public int TotalSent { get; set; }
        public int Successful { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    public class ReportEditRequestDto
    {
        public int SubmissionId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public CreateUsherSubmissionDto UpdatedData { get; set; } = new();
    }

    public class RejectionCommentDto
    {
        public int SubmissionId { get; set; }
        public string Comment { get; set; } = string.Empty;
        public string RejectedBy { get; set; } = string.Empty;
        public DateTime RejectedAt { get; set; }
    }
}