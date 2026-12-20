using MessMate.BLL.DTOs.Billing;
using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/utilitybills")]
    public class UtilityBillController : ControllerBase
    {
        private readonly IUtilityBillService _service;

        public UtilityBillController(IUtilityBillService service)
        {
            _service = service;
        }

        [HttpPost]
        [JwtAuthGuard]
        [MessMemberGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Create(
            CreateUtilityBillDto dto)
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            try
            {
                var result = await _service.CreateAsync(
                    messId, userId, dto);

                return StatusCode(
                    StatusCodes.Status201Created, result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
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

        [HttpPut("{id}")]
        [JwtAuthGuard]
        [MessMemberGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Update(
            int id, UpdateUtilityBillDto dto)
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            try
            {
                var result = await _service.UpdateAsync(
                    messId, id, dto);

                if (result == null)
                {
                    return NotFound(new
                    {
                        message = "Utility bill not found."
                    });
                }

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [JwtAuthGuard]
        [MessMemberGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Delete(int id)
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            bool deleted = await _service.DeleteAsync(messId, id);

            if (!deleted)
            {
                return NotFound(new
                {
                    message = "Utility bill not found."
                });
            }

            return NoContent();
        }
    }
}