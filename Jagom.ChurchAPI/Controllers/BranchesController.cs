using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JAGOM.Service.DTOs;
using JAGOM.Service.Services;
using System.Threading.Tasks;

namespace JAGOM.ChurchAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BranchesController : ControllerBase
    {
        private readonly IBranchService _branchService;

        public BranchesController(IBranchService branchService)
        {
            _branchService = branchService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllBranches()
        {
            var branches = await _branchService.GetAllBranchesAsync();
            return Ok(new { success = true, data = branches });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetBranchById(int id)
        {
            var branch = await _branchService.GetBranchByIdAsync(id);
            if (branch == null)
                return NotFound(new { message = "Branch not found" });

            return Ok(new { success = true, data = branch });
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> CreateBranch([FromBody] CreateBranchDto dto)
        {
            try
            {
                var branch = await _branchService.CreateBranchAsync(dto);
                return Ok(new { success = true, data = branch, message = "Branch created successfully" });
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> UpdateBranch(int id, [FromBody] UpdateBranchDto dto)
        {
            try
            {
                var branch = await _branchService.UpdateBranchAsync(id, dto);
                if (branch == null)
                    return NotFound(new { message = "Branch not found" });

                return Ok(new { success = true, data = branch, message = "Branch updated successfully" });
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            try
            {
                var result = await _branchService.DeleteBranchAsync(id);
                if (!result)
                    return NotFound(new { message = "Branch not found" });

                return Ok(new { success = true, message = "Branch deleted successfully" });
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }
    }
}