using System.Globalization;
using MessMate.BLL.DTOs.Bazar;
using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/deposits")]
    [JwtAuthGuard]
    [MessMemberGuard]
    public class DepositController : ControllerBase
    {
        private readonly IDepositService _depositService;

        public DepositController(IDepositService depositService)
        {
            _depositService = depositService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateDepositDto dto)
        {
            // The depositor and mess come from the JWT, never from the body.
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            DepositDto result = await _depositService.CreateDepositAsync(userId, messId, dto);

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

            List<DepositDto> result = await _depositService.GetDepositsAsync(messId, parsedMonth.Year, parsedMonth.Month);

            return Ok(result);
        }

        [HttpPut("{id}/approve")]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Approve(int id)
        {
            int managerId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            DepositResult result = await _depositService.ApproveDepositAsync(id, managerId, messId);

            if (result.Success == false)
            {
                if (result.NotFound)
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Deposit);
        }
    }
}