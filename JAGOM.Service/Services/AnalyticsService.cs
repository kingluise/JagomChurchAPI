using JAGOM.Core.Entities;
using JAGOM.Core.Enums;
using JAGOM.Core.Interfaces;
using JAGOM.Service.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JAGOM.Service.Services
{
    public interface IAnalyticsService
    {
        Task<AttendanceTrendDto> GetAttendanceTrendAsync(string period, int? branchId = null);
        Task<FinancialAnalyticsDto> GetFinancialAnalyticsAsync(string period, DateTime? startDate = null, DateTime? endDate = null, int? branchId = null);
        Task<BranchPerformanceSummary> GetBranchPerformanceRatingAsync(DateTime? startDate = null, DateTime? endDate = null);
        Task<BulkMessageResultDto> SendBulkMessageAsync(BulkMessageDto dto);
        Task<bool> RequestReportEditAsync(int submissionId, string reason, int userId);
        Task<UsherSubmissionResponseDto?> UpdateSubmissionWithEditAsync(int submissionId, CreateUsherSubmissionDto updatedData, int userId, string reason);
        Task<bool> AddRejectionCommentAsync(int submissionId, string comment, int userId);
        Task<string?> GetRejectionCommentAsync(int submissionId);

        // NEW: Finance Analytics Methods
        Task<FinanceTrendDto> GetFinanceTrendAsync(string period, DateTime? startDate = null, DateTime? endDate = null, int? branchId = null);
        Task<BranchFinanceComparisonDto> GetBranchFinanceComparisonAsync(string period, DateTime? startDate = null, DateTime? endDate = null);
        Task<FinancePerformanceRatingDto> GetFinancePerformanceRatingAsync(DateTime? startDate = null, DateTime? endDate = null);
    }

    public class AnalyticsService : IAnalyticsService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AnalyticsService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<AttendanceTrendDto> GetAttendanceTrendAsync(string period, int? branchId = null)
        {
            var endDate = DateTime.UtcNow.Date;
            var startDate = period.ToLower() switch
            {
                "week" => endDate.AddDays(-7),
                "month" => endDate.AddMonths(-1),
                "quarter" => endDate.AddMonths(-3),
                "year" => endDate.AddYears(-1),
                _ => endDate.AddMonths(-1)
            };

            var attendances = await _unitOfWork.Attendances.FindAsync(a => a.Date >= startDate && a.Date <= endDate);

            if (branchId.HasValue)
            {
                attendances = attendances.Where(a => a.BranchId == branchId.Value);
            }

            var dataPoints = new List<AttendanceDataPoint>();

            if (period.ToLower() == "week")
            {
                for (int i = 0; i < 7; i++)
                {
                    var date = startDate.AddDays(i);
                    var dayAttendances = attendances.Where(a => a.Date.Date == date.Date);
                    dataPoints.Add(new AttendanceDataPoint
                    {
                        Label = date.ToString("ddd, MMM d"),
                        TotalAttendance = dayAttendances.Count(),
                        AverageAttendance = dayAttendances.Count(),
                        ServiceCount = dayAttendances.Any() ? 1 : 0
                    });
                }
            }
            else if (period.ToLower() == "month")
            {
                var current = startDate;
                while (current <= endDate)
                {
                    var monthStart = new DateTime(current.Year, current.Month, 1);
                    var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                    var monthAttendances = attendances.Where(a => a.Date >= monthStart && a.Date <= monthEnd);

                    dataPoints.Add(new AttendanceDataPoint
                    {
                        Label = monthStart.ToString("MMM yyyy"),
                        TotalAttendance = monthAttendances.Count(),
                        AverageAttendance = monthAttendances.Any() ? monthAttendances.Count() / 4 : 0,
                        ServiceCount = monthAttendances.Select(a => a.Date.Date).Distinct().Count()
                    });

                    current = monthStart.AddMonths(1);
                }
            }
            else
            {
                // Group by month for quarter/year
                var grouped = attendances.GroupBy(a => new { a.Date.Year, a.Date.Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month);

                foreach (var group in grouped)
                {
                    dataPoints.Add(new AttendanceDataPoint
                    {
                        Label = new DateTime(group.Key.Year, group.Key.Month, 1).ToString("MMM yyyy"),
                        TotalAttendance = group.Count(),
                        AverageAttendance = group.Count() / 4,
                        ServiceCount = group.Select(a => a.Date.Date).Distinct().Count()
                    });
                }
            }

            return new AttendanceTrendDto
            {
                Period = period,
                StartDate = startDate,
                EndDate = endDate,
                Data = dataPoints
            };
        }

        public async Task<FinancialAnalyticsDto> GetFinancialAnalyticsAsync(string period, DateTime? startDate = null, DateTime? endDate = null, int? branchId = null)
        {
            var submissions = await _unitOfWork.UsherSubmissions.FindAsync(s => s.Status == SubmissionStatus.Approved);

            if (branchId.HasValue)
            {
                submissions = submissions.Where(s => s.BranchId == branchId.Value);
            }

            DateTime actualStartDate, actualEndDate;

            if (startDate.HasValue && endDate.HasValue)
            {
                actualStartDate = startDate.Value;
                actualEndDate = endDate.Value;
            }
            else
            {
                actualEndDate = DateTime.UtcNow.Date;
                actualStartDate = period.ToLower() switch
                {
                    "month" => actualEndDate.AddMonths(-1),
                    "quarter" => actualEndDate.AddMonths(-3),
                    "year" => actualEndDate.AddYears(-1),
                    _ => actualEndDate.AddMonths(-1)
                };
            }

            submissions = submissions.Where(s => s.Date >= actualStartDate && s.Date <= actualEndDate);

            var dataPoints = new List<FinancialDataPoint>();

            if (period.ToLower() == "month")
            {
                var current = actualStartDate;
                while (current <= actualEndDate)
                {
                    var monthStart = new DateTime(current.Year, current.Month, 1);
                    var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                    var monthSubmissions = submissions.Where(s => s.Date >= monthStart && s.Date <= monthEnd);

                    dataPoints.Add(new FinancialDataPoint
                    {
                        Period = monthStart.ToString("MMM yyyy"),
                        Tithe = monthSubmissions.Sum(s => s.Tithe),
                        Offering = monthSubmissions.Sum(s => s.Offering),
                        SpecialSeed = monthSubmissions.Sum(s => s.SpecialSeed),
                        Total = monthSubmissions.Sum(s => s.Total),
                        Attendance = monthSubmissions.Sum(s => s.TotalAttendance)
                    });

                    current = monthStart.AddMonths(1);
                }
            }
            else
            {
                var grouped = submissions.GroupBy(s => new { s.Date.Year, s.Date.Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month);

                foreach (var group in grouped)
                {
                    dataPoints.Add(new FinancialDataPoint
                    {
                        Period = new DateTime(group.Key.Year, group.Key.Month, 1).ToString("MMM yyyy"),
                        Tithe = group.Sum(s => s.Tithe),
                        Offering = group.Sum(s => s.Offering),
                        SpecialSeed = group.Sum(s => s.SpecialSeed),
                        Total = group.Sum(s => s.Total),
                        Attendance = group.Sum(s => s.TotalAttendance)
                    });
                }
            }

            return new FinancialAnalyticsDto
            {
                PeriodType = period,
                Data = dataPoints,
                BranchSummary = await GetBranchPerformanceRatingAsync(actualStartDate, actualEndDate)
            };
        }

        public async Task<BranchPerformanceSummary> GetBranchPerformanceRatingAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var submissions = await _unitOfWork.UsherSubmissions.FindAsync(s => s.Status == SubmissionStatus.Approved);

            if (startDate.HasValue)
                submissions = submissions.Where(s => s.Date >= startDate.Value);
            if (endDate.HasValue)
                submissions = submissions.Where(s => s.Date <= endDate.Value);

            var branches = await _unitOfWork.Branches.GetAllAsync();
            var branchPerformances = new List<BranchPerformanceRating>();
            decimal maxGiving = 0;

            foreach (var branch in branches)
            {
                var branchSubmissions = submissions.Where(s => s.BranchId == branch.Id);
                var totalGiving = branchSubmissions.Sum(s => s.Total);
                var totalAttendance = branchSubmissions.Sum(s => s.TotalAttendance);
                var serviceCount = branchSubmissions.Count();

                if (totalGiving > maxGiving) maxGiving = totalGiving;

                branchPerformances.Add(new BranchPerformanceRating
                {
                    BranchId = branch.Id,
                    BranchName = branch.Name,
                    TotalGiving = totalGiving,
                    TotalAttendance = totalAttendance,
                    AveragePerService = serviceCount > 0 ? totalGiving / serviceCount : 0,
                    Rating = 0,
                    Trend = "Stable",
                    PercentageChange = 0
                });
            }

            // Calculate ratings (1-5 stars based on percentage of max giving)
            foreach (var bp in branchPerformances)
            {
                if (maxGiving > 0)
                {
                    var percentage = (bp.TotalGiving / maxGiving) * 100;
                    bp.Rating = percentage switch
                    {
                        >= 80 => 5,
                        >= 60 => 4,
                        >= 40 => 3,
                        >= 20 => 2,
                        _ => 1
                    };
                }
                else
                {
                    bp.Rating = 1;
                }
            }

            var topBranch = branchPerformances.OrderByDescending(b => b.TotalGiving).FirstOrDefault();

            return new BranchPerformanceSummary
            {
                Branches = branchPerformances,
                TopPerformingBranch = topBranch?.BranchName ?? "N/A",
                OverallTotal = branchPerformances.Sum(b => b.TotalGiving)
            };
        }

        // ============================================
        // NEW FINANCE ANALYTICS METHODS
        // ============================================

        public async Task<FinanceTrendDto> GetFinanceTrendAsync(string period, DateTime? startDate = null, DateTime? endDate = null, int? branchId = null)
        {
            var submissions = await _unitOfWork.UsherSubmissions.FindAsync(s => s.Status == SubmissionStatus.Approved);

            if (branchId.HasValue)
            {
                submissions = submissions.Where(s => s.BranchId == branchId.Value);
            }

            DateTime actualStartDate, actualEndDate;

            if (startDate.HasValue && endDate.HasValue)
            {
                actualStartDate = startDate.Value;
                actualEndDate = endDate.Value;
            }
            else
            {
                actualEndDate = DateTime.UtcNow.Date;
                actualStartDate = period.ToLower() switch
                {
                    "weekly" => actualEndDate.AddDays(-7),
                    "monthly" => actualEndDate.AddMonths(-1),
                    "quarterly" => actualEndDate.AddMonths(-3),
                    "yearly" => actualEndDate.AddYears(-1),
                    _ => actualEndDate.AddMonths(-1)
                };
            }

            submissions = submissions.Where(s => s.Date >= actualStartDate && s.Date <= actualEndDate);

            var dataPoints = new List<FinanceTrendDataPoint>();

            if (period.ToLower() == "weekly")
            {
                for (int i = 0; i < 7; i++)
                {
                    var weekStart = actualStartDate.AddDays(i * 7);
                    var weekEnd = weekStart.AddDays(6);
                    var weekSubmissions = submissions.Where(s => s.Date >= weekStart && s.Date <= weekEnd);

                    dataPoints.Add(new FinanceTrendDataPoint
                    {
                        Period = $"Week {i + 1}",
                        Tithe = weekSubmissions.Sum(s => s.Tithe),
                        Offering = weekSubmissions.Sum(s => s.Offering),
                        SpecialSeed = weekSubmissions.Sum(s => s.SpecialSeed),
                        Total = weekSubmissions.Sum(s => s.Total)
                    });
                }
            }
            else if (period.ToLower() == "monthly")
            {
                var grouped = submissions.GroupBy(s => new { s.Date.Year, s.Date.Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month);

                foreach (var group in grouped)
                {
                    dataPoints.Add(new FinanceTrendDataPoint
                    {
                        Period = new DateTime(group.Key.Year, group.Key.Month, 1).ToString("MMM yyyy"),
                        Tithe = group.Sum(s => s.Tithe),
                        Offering = group.Sum(s => s.Offering),
                        SpecialSeed = group.Sum(s => s.SpecialSeed),
                        Total = group.Sum(s => s.Total)
                    });
                }
            }
            else if (period.ToLower() == "quarterly")
            {
                var grouped = submissions.GroupBy(s => new { s.Date.Year, Quarter = (s.Date.Month - 1) / 3 + 1 })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Quarter);

                foreach (var group in grouped)
                {
                    dataPoints.Add(new FinanceTrendDataPoint
                    {
                        Period = $"Q{group.Key.Quarter} {group.Key.Year}",
                        Tithe = group.Sum(s => s.Tithe),
                        Offering = group.Sum(s => s.Offering),
                        SpecialSeed = group.Sum(s => s.SpecialSeed),
                        Total = group.Sum(s => s.Total)
                    });
                }
            }
            else // yearly
            {
                var grouped = submissions.GroupBy(s => s.Date.Year)
                    .OrderBy(g => g.Key);

                foreach (var group in grouped)
                {
                    dataPoints.Add(new FinanceTrendDataPoint
                    {
                        Period = group.Key.ToString(),
                        Tithe = group.Sum(s => s.Tithe),
                        Offering = group.Sum(s => s.Offering),
                        SpecialSeed = group.Sum(s => s.SpecialSeed),
                        Total = group.Sum(s => s.Total)
                    });
                }
            }

            return new FinanceTrendDto
            {
                PeriodType = period,
                Data = dataPoints,
                Summary = new SummaryTotals
                {
                    TotalTithe = submissions.Sum(s => s.Tithe),
                    TotalOffering = submissions.Sum(s => s.Offering),
                    TotalSpecialSeed = submissions.Sum(s => s.SpecialSeed),
                    GrandTotal = submissions.Sum(s => s.Total)
                }
            };
        }

        public async Task<BranchFinanceComparisonDto> GetBranchFinanceComparisonAsync(string period, DateTime? startDate = null, DateTime? endDate = null)
        {
            var submissions = await _unitOfWork.UsherSubmissions.FindAsync(s => s.Status == SubmissionStatus.Approved);

            DateTime actualEndDate = endDate ?? DateTime.UtcNow.Date;
            DateTime actualStartDate = startDate ?? (period.ToLower() switch
            {
                "weekly" => actualEndDate.AddDays(-7),
                "monthly" => actualEndDate.AddMonths(-1),
                "quarterly" => actualEndDate.AddMonths(-3),
                "yearly" => actualEndDate.AddYears(-1),
                _ => actualEndDate.AddMonths(-1)
            });

            submissions = submissions.Where(s => s.Date >= actualStartDate && s.Date <= actualEndDate);

            var branches = await _unitOfWork.Branches.GetAllAsync();
            var totalGiving = submissions.Sum(s => s.Total);

            var branchData = new List<BranchFinanceData>();

            foreach (var branch in branches)
            {
                var branchSubmissions = submissions.Where(s => s.BranchId == branch.Id);
                var branchTotal = branchSubmissions.Sum(s => s.Total);

                branchData.Add(new BranchFinanceData
                {
                    BranchId = branch.Id,
                    BranchName = branch.Name,
                    TotalGiving = branchTotal,
                    Tithe = branchSubmissions.Sum(s => s.Tithe),
                    Offering = branchSubmissions.Sum(s => s.Offering),
                    SpecialSeed = branchSubmissions.Sum(s => s.SpecialSeed),
                    SubmissionCount = branchSubmissions.Count(),
                    PercentageOfTotal = totalGiving > 0 ? (double)(branchTotal / totalGiving * 100) : 0
                });
            }

            var sortedBranches = branchData.OrderByDescending(b => b.TotalGiving).ToList();
            var topBranch = sortedBranches.FirstOrDefault();

            return new BranchFinanceComparisonDto
            {
                PeriodType = period,
                Branches = sortedBranches,
                TopBranch = topBranch
            };
        }

        public async Task<FinancePerformanceRatingDto> GetFinancePerformanceRatingAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var submissions = await _unitOfWork.UsherSubmissions.FindAsync(s => s.Status == SubmissionStatus.Approved);

            if (startDate.HasValue)
                submissions = submissions.Where(s => s.Date >= startDate.Value);
            if (endDate.HasValue)
                submissions = submissions.Where(s => s.Date <= endDate.Value);

            var branches = await _unitOfWork.Branches.GetAllAsync();
            var branchRatings = new List<BranchRating>();
            decimal maxGiving = 0;

            // Calculate previous period for trend
            var previousPeriodStart = startDate?.AddMonths(-1) ?? DateTime.UtcNow.AddMonths(-2);
            var previousPeriodEnd = startDate?.AddDays(-1) ?? DateTime.UtcNow.AddMonths(-1);
            var previousSubmissions = await _unitOfWork.UsherSubmissions.FindAsync(s =>
                s.Status == SubmissionStatus.Approved && s.Date >= previousPeriodStart && s.Date <= previousPeriodEnd);

            foreach (var branch in branches)
            {
                var branchSubmissions = submissions.Where(s => s.BranchId == branch.Id);
                var currentTotal = branchSubmissions.Sum(s => s.Total);

                // Calculate previous period total for trend
                var previousBranchTotal = previousSubmissions.Where(s => s.BranchId == branch.Id).Sum(s => s.Total);
                var percentageChange = previousBranchTotal > 0
                    ? (double)((currentTotal - previousBranchTotal) / previousBranchTotal * 100)
                    : 0;

                if (currentTotal > maxGiving) maxGiving = currentTotal;

                var trend = percentageChange > 5 ? "Up" : percentageChange < -5 ? "Down" : "Stable";

                branchRatings.Add(new BranchRating
                {
                    BranchId = branch.Id,
                    BranchName = branch.Name,
                    TotalGiving = currentTotal,
                    Stars = 0,
                    Trend = trend,
                    PercentageChange = percentageChange
                });
            }

            // Calculate stars (1-5 based on percentage of max giving)
            foreach (var br in branchRatings)
            {
                if (maxGiving > 0)
                {
                    var percentage = (double)(br.TotalGiving / maxGiving * 100);
                    br.Stars = percentage >= 80 ? 5 : percentage >= 60 ? 4 : percentage >= 40 ? 3 : percentage >= 20 ? 2 : 1;
                }
                else
                {
                    br.Stars = 1;
                }
            }

            var topBranch = branchRatings.OrderByDescending(b => b.TotalGiving).FirstOrDefault();
            var overallTotal = branchRatings.Sum(b => b.TotalGiving);

            string recommendation = "";
            if (topBranch != null && topBranch.TotalGiving > 0)
            {
                recommendation = $"🎉 {topBranch.BranchName} is the top performing branch! Keep up the great work!";
                var lowPerformer = branchRatings.OrderBy(b => b.TotalGiving).FirstOrDefault();
                if (lowPerformer != null && lowPerformer.BranchId != topBranch.BranchId && lowPerformer.TotalGiving > 0)
                {
                    recommendation += $" {lowPerformer.BranchName} branch needs encouragement to increase giving.";
                }
            }

            return new FinancePerformanceRatingDto
            {
                BranchRatings = branchRatings.OrderByDescending(b => b.Stars).ThenByDescending(b => b.TotalGiving).ToList(),
                TopPerformingBranch = topBranch?.BranchName ?? "N/A",
                OverallTotal = overallTotal,
                Recommendation = recommendation
            };
        }

        public async Task<BulkMessageResultDto> SendBulkMessageAsync(BulkMessageDto dto)
        {
            var result = new BulkMessageResultDto();

            // Get members to message
            IEnumerable<Member> members;
            if (dto.MemberIds.Any())
            {
                members = await _unitOfWork.Members.FindAsync(m => dto.MemberIds.Contains(m.Id));
            }
            else if (dto.BranchIds.Any())
            {
                members = await _unitOfWork.Members.FindAsync(m => dto.BranchIds.Contains(m.BranchId));
            }
            else
            {
                members = await _unitOfWork.Members.GetAllAsync();
            }

            result.TotalSent = members.Count();

            // Simulate sending (in production, integrate with actual SMS/Email service)
            foreach (var member in members)
            {
                try
                {
                    // Here you would call your SMS/Email provider API
                    // For now, we'll simulate success
                    Console.WriteLine($"Sending {dto.Type} to {member.PhoneNumber}: {dto.Message}");
                    result.Successful++;
                }
                catch (Exception ex)
                {
                    result.Failed++;
                    result.Errors.Add($"Failed to send to {member.Name}: {ex.Message}");
                }
            }

            return result;
        }

        public async Task<bool> RequestReportEditAsync(int submissionId, string reason, int userId)
        {
            var submission = await _unitOfWork.UsherSubmissions.GetByIdAsync(submissionId);
            if (submission == null) return false;

            submission.EditReason = reason;
            submission.Status = SubmissionStatus.Pending; // Requires re-approval
            submission.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.UsherSubmissions.UpdateAsync(submission);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<UsherSubmissionResponseDto?> UpdateSubmissionWithEditAsync(int submissionId, CreateUsherSubmissionDto updatedData, int userId, string reason)
        {
            var submission = await _unitOfWork.UsherSubmissions.GetByIdAsync(submissionId);
            if (submission == null) return null;

            // Store old values for audit
            submission.EditReason = reason;
            submission.IsEdited = true;
            submission.EditedBy = userId;
            submission.EditedAt = DateTime.UtcNow;

            // Update with new values
            submission.TotalAttendance = updatedData.TotalAttendance;
            submission.Preacher = updatedData.Preacher;
            submission.MessageTitle = updatedData.MessageTitle;
            submission.Tithe = updatedData.Tithe;
            submission.Offering = updatedData.Offering;
            submission.SpecialSeed = updatedData.SpecialSeed;
            submission.Total = updatedData.Total;
            submission.ReceiptUrl = updatedData.ReceiptUrl;
            submission.Status = SubmissionStatus.Pending; // Requires re-approval
            submission.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.UsherSubmissions.UpdateAsync(submission);
            await _unitOfWork.CompleteAsync();

            // Return updated submission
            var branch = await _unitOfWork.Branches.GetByIdAsync(submission.BranchId);
            var submitter = await _unitOfWork.Users.GetByIdAsync(submission.SubmittedBy);

            return new UsherSubmissionResponseDto
            {
                Id = submission.Id,
                BranchId = submission.BranchId,
                BranchName = branch?.Name ?? "Unknown",
                Date = submission.Date,
                TotalAttendance = submission.TotalAttendance,
                Preacher = submission.Preacher,
                MessageTitle = submission.MessageTitle,
                Tithe = submission.Tithe,
                Offering = submission.Offering,
                SpecialSeed = submission.SpecialSeed,
                Total = submission.Total,
                ReceiptUrl = submission.ReceiptUrl,
                Status = submission.Status.ToString(),
                SubmittedBy = submitter?.Name ?? "Unknown",
                CreatedAt = submission.CreatedAt
            };
        }

        public async Task<bool> AddRejectionCommentAsync(int submissionId, string comment, int userId)
        {
            var submission = await _unitOfWork.UsherSubmissions.GetByIdAsync(submissionId);
            if (submission == null) return false;

            submission.RejectionReason = comment;
            submission.Status = SubmissionStatus.Rejected;
            submission.ApprovedBy = userId;
            submission.ApprovedAt = DateTime.UtcNow;
            submission.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.UsherSubmissions.UpdateAsync(submission);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<string?> GetRejectionCommentAsync(int submissionId)
        {
            var submission = await _unitOfWork.UsherSubmissions.GetByIdAsync(submissionId);
            return submission?.RejectionReason;
        }
    }
}