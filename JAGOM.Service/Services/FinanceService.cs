using JAGOM.Core.Enums;
using JAGOM.Core.Interfaces;
using JAGOM.Service.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JAGOM.Service.Services
{
    public interface IFinanceService
    {
        Task<IEnumerable<BranchPerformanceDto>> GetBranchPerformanceAsync(DateTime? startDate = null, DateTime? endDate = null, string? userRole = null, int? userBranchId = null);
        Task<FinanceReportDto> GenerateReportAsync(DateTime startDate, DateTime endDate, string? userRole = null, int? userBranchId = null);
    }

    public class FinanceService : IFinanceService
    {
        private readonly IUnitOfWork _unitOfWork;

        public FinanceService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<BranchPerformanceDto>> GetBranchPerformanceAsync(DateTime? startDate = null, DateTime? endDate = null, string? userRole = null, int? userBranchId = null)
        {
            var submissions = await _unitOfWork.UsherSubmissions.FindAsync(s => s.Status == SubmissionStatus.Approved);

            if (startDate.HasValue)
                submissions = submissions.Where(s => s.Date >= startDate.Value);
            if (endDate.HasValue)
                submissions = submissions.Where(s => s.Date <= endDate.Value);

            var branches = await _unitOfWork.Branches.GetAllAsync();
            var performance = new List<BranchPerformanceDto>();

            // Filter branches based on user role
            IEnumerable<JAGOM.Core.Entities.Branch> filteredBranches;

            if (userRole == "SuperAdmin")
            {
                // Super Admin can see all branches
                filteredBranches = branches;
            }
            else
            {
                // Regular users can only see their own branch
                filteredBranches = branches.Where(b => b.Id == userBranchId);
            }

            foreach (var branch in filteredBranches)
            {
                var branchSubmissions = submissions.Where(s => s.BranchId == branch.Id);

                performance.Add(new BranchPerformanceDto
                {
                    BranchId = branch.Id,
                    BranchName = branch.Name,
                    TotalAttendance = branchSubmissions.Sum(s => s.TotalAttendance),
                    TotalTithe = branchSubmissions.Sum(s => s.Tithe),
                    TotalOffering = branchSubmissions.Sum(s => s.Offering),
                    TotalSpecialSeed = branchSubmissions.Sum(s => s.SpecialSeed),
                    GrandTotal = branchSubmissions.Sum(s => s.Total),
                    SubmissionCount = branchSubmissions.Count()
                });
            }

            return performance;
        }

        public async Task<FinanceReportDto> GenerateReportAsync(DateTime startDate, DateTime endDate, string? userRole = null, int? userBranchId = null)
        {
            var performance = await GetBranchPerformanceAsync(startDate, endDate, userRole, userBranchId);

            return new FinanceReportDto
            {
                StartDate = startDate,
                EndDate = endDate,
                BranchPerformances = performance.ToList(),
                OverallTotal = performance.Sum(p => p.GrandTotal),
                TotalSubmissions = performance.Sum(p => p.SubmissionCount)
            };
        }
    }
}