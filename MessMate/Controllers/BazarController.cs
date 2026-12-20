using System.Globalization;
using MessMate.BLL.DTOs.Bazar;
using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/bazar")]
    [JwtAuthGuard]
    [MessMemberGuard]
    public class BazarController : ControllerBase
    {
        private readonly IBazarService _bazarService;

        public BazarController(IBazarService bazarService)
        {
            _bazarService = bazarService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateBazarDto dto)
        {
            // The guards filled Items from the JWT; the body never supplies the buyer, role, or mess.
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);
            string role = Convert.ToString(HttpContext.Items["Role"]) ?? string.Empty;

            BazarDto result = await _bazarService.CreateBazarAsync(userId, messId, role, dto);

            return StatusCode(201, result);
        }

        [HttpGet]
        public async Task<IActionResult> GetByMonth([FromQuery] string? month)
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            // No month in the URL means the current month.
            DateTime parsedMonth = DateTime.Today;
            if (string.IsNullOrEmpty(month) == false)
            {
                bool isValid = DateTime.TryParseExact(
                    month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedMonth);

                if (isValid == false)
                {
                    return BadRequest(new { message = "month must look like 2026-12." });
                }
            }

            List<BazarDto> result = await _bazarService.GetBazarsAsync(messId, parsedMonth.Year, parsedMonth.Month);

            return Ok(result);
        }

        [HttpPut("{id}/approve")]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Approve(int id)
        {
            int managerId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            BazarResult result = await _bazarService.ApproveBazarAsync(id, managerId, messId);

            if (result.Success == false)
            {
                if (result.NotFound)
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Bazar);
        }

        [HttpPut("{id}/reject")]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Reject(int id)
        {
            int managerId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            BazarResult result = await _bazarService.RejectBazarAsync(id, managerId, messId);

            if (result.Success == false)
            {
                if (result.NotFound)
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Bazar);
        }
    }
}