using MessMate.BLL.DTOs.Billing;

namespace MessMate.BLL.Services
{
    public interface IUtilityBillService
    {
        Task<UtilityBillDto> CreateAsync(
            int messId, int userId, CreateUtilityBillDto dto);

        Task<List<UtilityBillDto>> GetByMonthAsync(
            int messId, string month);

        Task<UtilityBillDto?> UpdateAsync(
            int messId, int id, UpdateUtilityBillDto dto);

        Task<bool> DeleteAsync(int messId, int id);
    }
}