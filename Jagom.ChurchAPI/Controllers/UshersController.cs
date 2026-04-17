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
    public class UshersController : ControllerBase
    {
        private readonly IUsherService _usherService;

        public UshersController(IUsherService usherService)
        {
            _usherService = usherService;
        }

        [HttpPost("submit")]
        public async Task<IActionResult> CreateSubmission([FromBody] CreateUsherSubmissionDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
                var submission = await _usherService.CreateSubmissionAsync(dto, userId);
                return Ok(new { success = true, data = submission, message = "Usher report submitted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("submissions")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetAllSubmissions([FromQuery] string? status)
        {
            try
            {
                // Get current user's role and branch
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
                int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

                var submissions = await _usherService.GetAllSubmissionsAsync(status, userRole, userBranchId);
                return Ok(new { success = true, data = submissions });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        [HttpGet("submissions/{id}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetSubmissionById(int id)
        {
            try
            {
                var submission = await _usherService.GetSubmissionByIdAsync(id);
                if (submission == null)
                    return NotFound(new { success = false, message = "Submission not found" });

                return Ok(new { success = true, data = submission });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}