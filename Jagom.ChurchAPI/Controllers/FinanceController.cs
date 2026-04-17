using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JAGOM.Core.Enums;
using JAGOM.Service.DTOs;
using JAGOM.Service.Services;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace JAGOM.ChurchAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class FinanceController : ControllerBase
    {
        private readonly IUsherService _usherService;
        private readonly IFinanceService _financeService;

        public FinanceController(IUsherService usherService, IFinanceService financeService)
        {
            _usherService = usherService;
            _financeService = financeService;
        }

        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingApprovals()
        {
            // Get current user's role and branch
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
            int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

            var submissions = await _usherService.GetAllSubmissionsAsync("pending", userRole, userBranchId);
            return Ok(new { success = true, data = submissions });
        }

        [HttpPost("approve/{submissionId}")]
        public async Task<IActionResult> ApproveSubmission(int submissionId)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var submission = await _usherService.UpdateSubmissionStatusAsync(submissionId, SubmissionStatus.Approved, userId);

            if (submission == null)
                return NotFound(new { message = "Submission not found" });

            return Ok(new { success = true, data = submission, message = "Submission approved successfully" });
        }

        [HttpPost("reject/{submissionId}")]
        public async Task<IActionResult> RejectSubmission(int submissionId)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var submission = await _usherService.UpdateSubmissionStatusAsync(submissionId, SubmissionStatus.Rejected, userId);

            if (submission == null)
                return NotFound(new { message = "Submission not found" });

            return Ok(new { success = true, data = submission, message = "Submission rejected successfully" });
        }

        [HttpGet("branch-performance")]
        public async Task<IActionResult> GetBranchPerformance([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            // Get current user's role and branch
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
            int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

            var performance = await _financeService.GetBranchPerformanceAsync(startDate, endDate, userRole, userBranchId);
            return Ok(new { success = true, data = performance });
        }

        [HttpGet("reports")]
        public async Task<IActionResult> GenerateReport([FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            // Get current user's role and branch
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
            int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

            var report = await _financeService.GenerateReportAsync(startDate, endDate, userRole, userBranchId);
            return Ok(new { success = true, data = report });
        }
    }
}