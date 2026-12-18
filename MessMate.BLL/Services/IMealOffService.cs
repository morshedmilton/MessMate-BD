using MessMate.BLL.DTOs.Meal;

namespace MessMate.BLL.Services
{
    public interface IMealOffService
    {
        Task<MealOffResult> CreateMealOffAsync(int userId, int messId, CreateMealOffDto dto);

        Task<MealOffResult> GetMealOffsAsync(int messId);

        Task<MealOffResult> ReviewMealOffAsync(int managerUserId, int messId, int id, ReviewMealOffDto dto);
    }
}
