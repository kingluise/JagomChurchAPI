using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JAGOM.Service.DTOs;
using JAGOM.Service.Services;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace JAGOM.ChurchAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AnalyticsController : ControllerBase
    {
        private readonly IAnalyticsService _analyticsService;
        private readonly IUsherService _usherService;

        public AnalyticsController(IAnalyticsService analyticsService, IUsherService usherService)
        {
            _analyticsService = analyticsService;
            _usherService = usherService;
        }

        [HttpGet("attendance-trend")]
        public async Task<IActionResult> GetAttendanceTrend([FromQuery] string period, [FromQuery] int? branchId)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
            int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

            if (userRole != "SuperAdmin" && userBranchId.HasValue)
            {
                branchId = userBranchId;
            }

            var result = await _analyticsService.GetAttendanceTrendAsync(period, branchId);
            return Ok(new { success = true, data = result });
        }

        [HttpGet("financial-analytics")]
        public async Task<IActionResult> GetFinancialAnalytics([FromQuery] string period, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, [FromQuery] int? branchId)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
            int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

            if (userRole != "SuperAdmin" && userBranchId.HasValue)
            {
                branchId = userBranchId;
            }

            var result = await _analyticsService.GetFinancialAnalyticsAsync(period, startDate, endDate, branchId);
            return Ok(new { success = true, data = result });
        }

        [HttpGet("branch-performance-rating")]
        public async Task<IActionResult> GetBranchPerformanceRating([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var result = await _analyticsService.GetBranchPerformanceRatingAsync(startDate, endDate);
            return Ok(new { success = true, data = result });
        }

        // ============================================
        // FINANCE CHARTS ENDPOINTS - NOW UNCOMMENTED
        // ============================================

        [HttpGet("finance-trend")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetFinanceTrend([FromQuery] string period, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null, [FromQuery] int? branchId = null)
        {
            try
            {
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
                int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

                if (userRole != "SuperAdmin" && userBranchId.HasValue)
                {
                    branchId = userBranchId;
                }

                var result = await _analyticsService.GetFinanceTrendAsync(period, startDate, endDate, branchId);
                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("branch-finance-comparison")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetBranchFinanceComparison([FromQuery] string period, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var result = await _analyticsService.GetBranchFinanceComparisonAsync(period, startDate, endDate);
                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("finance-performance-rating")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetFinancePerformanceRating([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var result = await _analyticsService.GetFinancePerformanceRatingAsync(startDate, endDate);
                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("bulk-message")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> SendBulkMessage([FromBody] BulkMessageDto dto)
        {
            var result = await _analyticsService.SendBulkMessageAsync(dto);
            return Ok(new { success = true, data = result });
        }

        [HttpPost("request-edit/{submissionId}")]
        public async Task<IActionResult> RequestReportEdit(int submissionId, [FromBody] string reason)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var result = await _analyticsService.RequestReportEditAsync(submissionId, reason, userId);

            if (!result)
                return NotFound(new { message = "Submission not found" });

            return Ok(new { success = true, message = "Edit request submitted. Awaiting approval." });
        }

        [HttpPut("edit-submission/{submissionId}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> EditSubmission(int submissionId, [FromBody] CreateUsherSubmissionDto updatedData, [FromQuery] string reason)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var result = await _analyticsService.UpdateSubmissionWithEditAsync(submissionId, updatedData, userId, reason);

            if (result == null)
                return NotFound(new { message = "Submission not found" });

            return Ok(new { success = true, data = result, message = "Submission updated and pending re-approval" });
        }

        [HttpPost("reject-with-comment/{submissionId}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> RejectWithComment(int submissionId, [FromBody] string comment)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var result = await _analyticsService.AddRejectionCommentAsync(submissionId, comment, userId);

            if (!result)
                return NotFound(new { message = "Submission not found" });

            return Ok(new { success = true, message = "Submission rejected with comment" });
        }

        [HttpGet("rejection-comment/{submissionId}")]
        public async Task<IActionResult> GetRejectionComment(int submissionId)
        {
            var comment = await _analyticsService.GetRejectionCommentAsync(submissionId);
            return Ok(new { success = true, data = comment });
        }
    }
}