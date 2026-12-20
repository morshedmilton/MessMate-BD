using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/statements")]
    public class StatementController : ControllerBase
    {
        private readonly IStatementService _service;

        public StatementController(IStatementService service)
        {
            _service = service;
        }

        [HttpPost("generate")]
        [JwtAuthGuard]
        [MessMemberGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Generate(
            [FromQuery] string month)
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            try
            {
                var result = await _service.GenerateAsync(
                    messId, month);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex) when (
                ex.Message == "No mess members found." ||
                ex.Message == "Monthly records contain former mess members." ||
                ex.Message == "Cannot distribute bazar expenses without meals.")
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpGet]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> GetByMonth(
            [FromQuery] string month)
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            try
            {
                var result = await _service.GetByMonthAsync(
                    messId, month);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("my")]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> GetMyStatement(
            [FromQuery] string month)
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            try
            {
                var result = await _service.GetMyStatementAsync(
                    messId, userId, month);

                if (result == null)
                {
                    return NotFound(new
                    {
                        message = "Monthly statement not found."
                    });
                }

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}