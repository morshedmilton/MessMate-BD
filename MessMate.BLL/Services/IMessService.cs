using MessMate.BLL.DTOs.Mess;

namespace MessMate.BLL.Services
{
    public interface IMessService
    {
        Task<MessResult> CreateMessAsync(int managerUserId, CreateMessDto dto);

        Task<MessResult> GetMyMessAsync(int userId);

        Task<MessResult> UpdateMessAsync(int managerId, int messId, UpdateMessDto dto);

        Task<MessResult> RemoveMemberAsync(int managerId, int messId, int userId);
    }
}
