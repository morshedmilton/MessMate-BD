using MessMate.BLL.DTOs.Bazar;

namespace MessMate.BLL.Services
{
    public interface IDepositService
    {
        Task<DepositDto> CreateDepositAsync(int userId, int messId, CreateDepositDto dto);

        Task<List<DepositDto>> GetDepositsAsync(int messId, int year, int month);

        Task<DepositResult> ApproveDepositAsync(int depositId, int managerUserId, int messId);
    }
}