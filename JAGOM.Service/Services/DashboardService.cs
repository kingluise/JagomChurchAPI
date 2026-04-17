using JAGOM.Core.Enums;
using JAGOM.Core.Interfaces;
using JAGOM.Service.DTOs;
using System;
using System.Threading.Tasks;

namespace JAGOM.Service.Services
{
    public interface IDashboardService
    {
        Task<DashboardSummaryDto> GetDashboardSummaryAsync(string? userRole = null, int? userBranchId = null);
    }

    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DashboardService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(string? userRole = null, int? userBranchId = null)
        {
            int totalMembers;
            int todaysAttendance;
            int totalBranches;
            int pendingApprovals;

            if (userRole == "SuperAdmin")
            {
                // Super Admin can see all data
                totalMembers = await _unitOfWork.Members.CountAsync();
                todaysAttendance = await _unitOfWork.Attendances.CountAsync(a => a.Date.Date == DateTime.UtcNow.Date);
                totalBranches = await _unitOfWork.Branches.CountAsync();
                pendingApprovals = await _unitOfWork.UsherSubmissions.CountAsync(s => s.Status == SubmissionStatus.Pending);
            }
            else
            {
                // Regular users can only see their own branch data
                totalMembers = await _unitOfWork.Members.CountAsync(m => m.BranchId == userBranchId);
                todaysAttendance = await _unitOfWork.Attendances.CountAsync(a => a.Date.Date == DateTime.UtcNow.Date && a.BranchId == userBranchId);
                totalBranches = 1; // They only have access to one branch
                pendingApprovals = await _unitOfWork.UsherSubmissions.CountAsync(s => s.Status == SubmissionStatus.Pending && s.BranchId == userBranchId);
            }

            return new DashboardSummaryDto
            {
                TotalMembers = totalMembers,
                TodaysAttendance = todaysAttendance,
                TotalBranches = totalBranches,
                PendingFinanceApprovals = pendingApprovals
            };
        }
    }
}