using MessMate.BLL.DTOs.Meal;

namespace MessMate.BLL.Services
{
    public interface IMealService
    {
        Task<MealResult> CreateMealAsync(int userId, int messId, CreateMealDto dto);

        Task<MealResult> GetMealsAsync(int messId, string? month);

        Task<MealResult> UpdateMealAsync(int userId, int messId, string role, int id, UpdateMealDto dto);

        Task<MealResult> DeleteMealAsync(int messId, int id);
    }
}
