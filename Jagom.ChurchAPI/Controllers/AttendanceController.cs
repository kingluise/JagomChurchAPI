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
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _attendanceService;

        public AttendanceController(IAttendanceService attendanceService)
        {
            _attendanceService = attendanceService;
        }

        [HttpGet("members")]
        public async Task<IActionResult> GetAllMembers([FromQuery] int? branchId)
        {
            // Get current user's role and branch
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
            int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

            var members = await _attendanceService.GetAllMembersAsync(branchId, userRole, userBranchId);
            return Ok(new { success = true, data = members });
        }

        [HttpGet("members/{id}")]
        public async Task<IActionResult> GetMemberById(int id)
        {
            var member = await _attendanceService.GetMemberByIdAsync(id);
            if (member == null)
                return NotFound(new { message = "Member not found" });

            return Ok(new { success = true, data = member });
        }

        [HttpPost("members")]
        public async Task<IActionResult> CreateMember([FromBody] CreateMemberDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var member = await _attendanceService.CreateMemberAsync(dto, userId);
            return Ok(new { success = true, data = member, message = "Member created successfully" });
        }

        [HttpPut("members/{id}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> UpdateMember(int id, [FromBody] UpdateMemberDto dto)
        {
            var member = await _attendanceService.UpdateMemberAsync(id, dto);
            if (member == null)
                return NotFound(new { message = "Member not found" });

            return Ok(new { success = true, data = member, message = "Member updated successfully" });
        }

        [HttpDelete("members/{id}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> DeleteMember(int id)
        {
            var result = await _attendanceService.DeleteMemberAsync(id);
            if (!result)
                return NotFound(new { message = "Member not found" });

            return Ok(new { success = true, message = "Member deleted successfully" });
        }

        [HttpPost("mark")]
        public async Task<IActionResult> MarkAttendance([FromBody] MarkAttendanceDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
                var attendance = await _attendanceService.MarkAttendanceAsync(dto, userId);
                return Ok(new { success = true, data = attendance, message = "Attendance marked successfully" });
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("records")]
        public async Task<IActionResult> GetAttendanceByDate([FromQuery] DateTime date, [FromQuery] int? branchId)
        {
            // Get current user's role and branch
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userBranchIdClaim = User.FindFirst("BranchId")?.Value;
            int? userBranchId = userBranchIdClaim != null ? int.Parse(userBranchIdClaim) : null;

            var attendances = await _attendanceService.GetAttendanceByDateAsync(date, branchId, userRole, userBranchId);
            return Ok(new { success = true, data = attendances });
        }
    }
}