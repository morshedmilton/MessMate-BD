using MessMate.BLL.DTOs.Mess;

namespace MessMate.BLL.Services
{
    public interface IInvitationService
    {
        Task<List<UserSearchDto>> SearchUserAsync(string username, int messId);

        Task<InvitationResult> InviteByUsernameAsync(int managerId, int messId, InviteByUsernameDto dto);

        Task<InviteLinkResponseDto?> CreateLinkInviteAsync(int managerId, int messId);

        Task<List<InvitationDto>> GetMyNotificationsAsync(int userId);

        Task<InvitePreviewDto?> PreviewTokenAsync(string token);

        Task<InvitationResult> AcceptAsync(int invitationId, int userId);

        Task<InvitationResult> RejectAsync(int invitationId, int userId);

        Task<InvitationResult> AcceptByTokenAsync(string token, int userId);
    }
}
