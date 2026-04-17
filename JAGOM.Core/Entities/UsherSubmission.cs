using JAGOM.Core.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JAGOM.Core.Entities
{
    public class UsherSubmission : BaseEntity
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
        public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;
        public int SubmittedBy { get; set; }
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        // Add these properties
        public bool IsEdited { get; set; } = false;
        public int? EditedBy { get; set; }
        public DateTime? EditedAt { get; set; }
        public string? EditReason { get; set; }
        public string? RejectionReason { get; set; }
        public string? ApprovalComment { get; set; }

        // Navigation property
        public virtual User? Editor { get; set; }

        // Navigation properties
        public virtual Branch? Branch { get; set; }
        public virtual User? Submitter { get; set; }
        public virtual User? Approver { get; set; }


    }
}
