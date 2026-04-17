using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Service.DTOs
{
    public class CreateUsherSubmissionDto
    {
        public int BranchId { get; set; }
        public DateTime Date { get; set; }
        public int TotalAttendance { get; set; }
        public string Preacher { get; set; } = string.Empty;
        public string MessageTitle { get; set; } = string.Empty;
        public decimal Tithe { get; set; }
        public decimal Offering { get; set; }
        public decimal SpecialSeed { get; set; }
        public decimal Total { get; set; }
        public string? ReceiptUrl { get; set; }
    }

    public class UsherSubmissionResponseDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public int TotalAttendance { get; set; }
        public string Preacher { get; set; } = string.Empty;
        public string MessageTitle { get; set; } = string.Empty;
        public decimal Tithe { get; set; }
        public decimal Offering { get; set; }
        public decimal SpecialSeed { get; set; }
        public decimal Total { get; set; }
        public string? ReceiptUrl { get; set; }
        public string Status { get; set; } = string.Empty;
        public string SubmittedBy { get; set; } = string.Empty;
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
