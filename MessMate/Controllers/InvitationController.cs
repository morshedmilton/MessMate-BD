using MessMate.BLL.DTOs.Mess;
using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/invitations")]
    public class InvitationController : ControllerBase
    {
        private readonly IInvitationService _invitationService;

        public InvitationController(IInvitationService invitationService)
        {
            _invitationService = invitationService;
        }

        [HttpGet("search-user")]
        [JwtAuthGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> SearchUser([FromQuery] string? username)
        {
            // The manager's own mess comes from the JWT, never from the query string.
            int? messId = (int?)HttpContext.Items["MessId"];
            if (messId == null)
            {
                return BadRequest(new { message = "You have not joined a mess yet." });
            }

            List<UserSearchDto> users = await _invitationService.SearchUserAsync(username ?? string.Empty, messId.Value);

            return Ok(users);
        }

        [HttpPost("by-username")]
        [JwtAuthGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> InviteByUsername(InviteByUsernameDto dto)
        {
            int managerId = Convert.ToInt32(HttpContext.Items["UserId"]);

            int? messId = (int?)HttpContext.Items["MessId"];
            if (messId == null)
            {
                return BadRequest(new { message = "You have not joined a mess yet." });
            }

            InvitationResult result = await _invitationService.InviteByUsernameAsync(managerId, messId.Value, dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message, invitation = result.Invitation });
        }

        [HttpPost("link")]
        [JwtAuthGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> CreateLink()
        {
            int managerId = Convert.ToInt32(HttpContext.Items["UserId"]);

            int? messId = (int?)HttpContext.Items["MessId"];
            if (messId == null)
            {
                return BadRequest(new { message = "You have not joined a mess yet." });
            }

            InviteLinkResponseDto? link = await _invitationService.CreateLinkInviteAsync(managerId, messId.Value);

            // Null means the caller does not manage this mess, so 403 is the honest answer.
            if (link == null)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only the mess manager can create an invite link." });
            }

            return Ok(link);
        }

        [HttpGet("my-notifications")]
        [JwtAuthGuard]
        public async Task<IActionResult> GetMyNotifications()
        {
            // Notifications are per user and cross-mess, so no MessMemberGuard here.
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);

            List<InvitationDto> invitations = await _invitationService.GetMyNotificationsAsync(userId);

            return Ok(invitations);
        }

        [HttpGet("preview/{token}")]
        public async Task<IActionResult> Preview(string token)
        {
            // Public on purpose: the invitee is not logged in yet and only sees the mess name.
            InvitePreviewDto? preview = await _invitationService.PreviewTokenAsync(token);

            if (preview == null)
            {
                return NotFound(new { message = "This invitation link is not valid." });
            }

            return Ok(preview);
        }

        [HttpPost("{id}/accept")]
        [JwtAuthGuard]
        public async Task<IActionResult> Accept(int id)
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);

            InvitationResult result = await _invitationService.AcceptAsync(id, userId);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            // The refreshed token travels with the accepted invite, because the MessId claim just changed.
            return Ok(new { message = result.Message, invitation = result.Invitation, token = result.Token, expiresAt = result.ExpiresAt });
        }

        [HttpPost("{id}/reject")]
        [JwtAuthGuard]
        public async Task<IActionResult> Reject(int id)
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);

            InvitationResult result = await _invitationService.RejectAsync(id, userId);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPost("accept-by-token/{token}")]
        [JwtAuthGuard]
        public async Task<IActionResult> AcceptByToken(string token)
        {
            // The guard is the login gate: an anonymous caller never reaches the accept logic.
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);

            InvitationResult result = await _invitationService.AcceptByTokenAsync(token, userId);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            // Same as accept-by-id: hand back a token that already carries the joined MessId.
            return Ok(new { message = result.Message, invitation = result.Invitation, token = result.Token, expiresAt = result.ExpiresAt });
        }
    }
}
