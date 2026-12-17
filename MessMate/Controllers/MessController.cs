using MessMate.BLL.DTOs.Mess;
using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/mess")]
    public class MessController : ControllerBase
    {
        private readonly IMessService _messService;

        public MessController(IMessService messService)
        {
            _messService = messService;
        }

        [HttpPost]
        [JwtAuthGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Create(CreateMessDto dto)
        {
            // The guards filled Items from the JWT; the body never supplies the manager id.
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);

            MessResult result = await _messService.CreateMessAsync(userId, dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            // The response carries the refreshed token and the new mess in one payload.
            return Ok(result);
        }

        [HttpGet("my")]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> GetMyMess()
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);

            MessResult result = await _messService.GetMyMessAsync(userId);

            if (result.Success == false)
            {
                return NotFound(new { message = result.Message });
            }

            return Ok(result.Mess);
        }

        [HttpPut("{id}")]
        [JwtAuthGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Update(int id, UpdateMessDto dto)
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);

            MessResult result = await _messService.UpdateMessAsync(userId, id, dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Mess);
        }

        [HttpDelete("{id}/members/{userId}")]
        [JwtAuthGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> RemoveMember(int id, int userId)
        {
            // The caller is the manager from the token; the route userId is the member to remove.
            int managerId = Convert.ToInt32(HttpContext.Items["UserId"]);

            MessResult result = await _messService.RemoveMemberAsync(managerId, id, userId);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }
    }
}
