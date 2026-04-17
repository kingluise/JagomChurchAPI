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
    public interface IUsherService
    {
        Task<UsherSubmissionResponseDto> CreateSubmissionAsync(CreateUsherSubmissionDto dto, int userId);
        Task<IEnumerable<UsherSubmissionResponseDto>> GetAllSubmissionsAsync(string? status = null, string? userRole = null, int? userBranchId = null);
        Task<UsherSubmissionResponseDto?> GetSubmissionByIdAsync(int id);
        Task<UsherSubmissionResponseDto?> UpdateSubmissionStatusAsync(int id, SubmissionStatus status, int approvedBy);
    }

    public class UsherService : IUsherService
    {
        private readonly IUnitOfWork _unitOfWork;

        public UsherService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<UsherSubmissionResponseDto> CreateSubmissionAsync(CreateUsherSubmissionDto dto, int userId)
        {
            var submission = new UsherSubmission
            {
                BranchId = dto.BranchId,
                Date = dto.Date,
                TotalAttendance = dto.TotalAttendance,
                Preacher = dto.Preacher ?? string.Empty,
                MessageTitle = dto.MessageTitle ?? string.Empty,
                Tithe = dto.Tithe,
                Offering = dto.Offering,
                SpecialSeed = dto.SpecialSeed,
                Total = dto.Total,
                ReceiptUrl = dto.ReceiptUrl,
                Status = SubmissionStatus.Pending,
                SubmittedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.UsherSubmissions.AddAsync(submission);
            await _unitOfWork.CompleteAsync();

            return await GetSubmissionByIdAsync(submission.Id) ?? throw new Exception("Failed to create submission");
        }

        public async Task<IEnumerable<UsherSubmissionResponseDto>> GetAllSubmissionsAsync(string? status = null, string? userRole = null, int? userBranchId = null)
        {
            // Get all submissions
            var allSubmissions = await _unitOfWork.UsherSubmissions.GetAllAsync();

            // If no submissions, return empty list
            if (allSubmissions == null || !allSubmissions.Any())
            {
                return new List<UsherSubmissionResponseDto>();
            }

            // Filter by user role and branch
            IEnumerable<UsherSubmission> filteredSubmissions;

            if (userRole == "SuperAdmin")
            {
                // Super Admin can see all submissions
                filteredSubmissions = allSubmissions;
            }
            else
            {
                // Regular users can only see their own branch submissions
                filteredSubmissions = allSubmissions.Where(s => s.BranchId == userBranchId);
            }

            // Apply status filter if needed
            if (!string.IsNullOrEmpty(status))
            {
                filteredSubmissions = filteredSubmissions.Where(s =>
                    s.Status.ToString().Equals(status, StringComparison.OrdinalIgnoreCase));
            }

            // Get branches and users
            var branches = await _unitOfWork.Branches.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();

            var result = new List<UsherSubmissionResponseDto>();

            foreach (var s in filteredSubmissions)
            {
                var branch = branches.FirstOrDefault(b => b.Id == s.BranchId);
                var submitter = users.FirstOrDefault(u => u.Id == s.SubmittedBy);
                var approver = s.ApprovedBy.HasValue ? users.FirstOrDefault(u => u.Id == s.ApprovedBy.Value) : null;

                result.Add(new UsherSubmissionResponseDto
                {
                    Id = s.Id,
                    BranchId = s.BranchId,
                    BranchName = branch?.Name ?? "Unknown",
                    Date = s.Date,
                    TotalAttendance = s.TotalAttendance,
                    Preacher = s.Preacher ?? string.Empty,
                    MessageTitle = s.MessageTitle ?? string.Empty,
                    Tithe = s.Tithe,
                    Offering = s.Offering,
                    SpecialSeed = s.SpecialSeed,
                    Total = s.Total,
                    ReceiptUrl = s.ReceiptUrl,
                    Status = s.Status.ToString(),
                    SubmittedBy = submitter?.Name ?? "Unknown",
                    ApprovedBy = approver?.Name,
                    ApprovedAt = s.ApprovedAt,
                    CreatedAt = s.CreatedAt
                });
            }

            return result;
        }

        public async Task<UsherSubmissionResponseDto?> GetSubmissionByIdAsync(int id)
        {
            var submission = await _unitOfWork.UsherSubmissions.GetByIdAsync(id);
            if (submission == null) return null;

            var branch = await _unitOfWork.Branches.GetByIdAsync(submission.BranchId);
            var submitter = await _unitOfWork.Users.GetByIdAsync(submission.SubmittedBy);
            var approver = submission.ApprovedBy.HasValue ? await _unitOfWork.Users.GetByIdAsync(submission.ApprovedBy.Value) : null;

            return new UsherSubmissionResponseDto
            {
                Id = submission.Id,
                BranchId = submission.BranchId,
                BranchName = branch?.Name ?? "Unknown",
                Date = submission.Date,
                TotalAttendance = submission.TotalAttendance,
                Preacher = submission.Preacher ?? string.Empty,
                MessageTitle = submission.MessageTitle ?? string.Empty,
                Tithe = submission.Tithe,
                Offering = submission.Offering,
                SpecialSeed = submission.SpecialSeed,
                Total = submission.Total,
                ReceiptUrl = submission.ReceiptUrl,
                Status = submission.Status.ToString(),
                SubmittedBy = submitter?.Name ?? "Unknown",
                ApprovedBy = approver?.Name,
                ApprovedAt = submission.ApprovedAt,
                CreatedAt = submission.CreatedAt
            };
        }

        public async Task<UsherSubmissionResponseDto?> UpdateSubmissionStatusAsync(int id, SubmissionStatus status, int approvedBy)
        {
            var submission = await _unitOfWork.UsherSubmissions.GetByIdAsync(id);
            if (submission == null) return null;

            submission.Status = status;
            submission.ApprovedBy = approvedBy;
            submission.ApprovedAt = DateTime.UtcNow;
            submission.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.UsherSubmissions.UpdateAsync(submission);
            await _unitOfWork.CompleteAsync();

            return await GetSubmissionByIdAsync(id);
        }
    }
}