using MessMate.BLL.DTOs.Bazar;

namespace MessMate.BLL.Services
{
    public interface IBazarService
    {
        Task<BazarDto> CreateBazarAsync(int userId, int messId, string role, CreateBazarDto dto);

        Task<List<BazarDto>> GetBazarsAsync(int messId, int year, int month);

        Task<BazarResult> ApproveBazarAsync(int bazarId, int managerUserId, int messId);

        Task<BazarResult> RejectBazarAsync(int bazarId, int managerUserId, int messId);
    }
}