using System.Globalization;
using AutoMapper;
using MessMate.BLL.DTOs.Meal;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;

namespace MessMate.BLL.Services
{
    // One small result for all four meal actions, the same idea as MessResult:
    // the controller reads the flags and picks 400, 403 or 404.
    public class MealResult
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public bool NotFound { get; set; }

        public bool Forbidden { get; set; }

        public MealDto? Meal { get; set; }

        public List<MealDto> Meals { get; set; } = new List<MealDto>();
    }

    public class MealService : IMealService
    {
        private readonly IMealRepository _mealRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;

        public MealService(
            IMealRepository mealRepository,
            IUserRepository userRepository,
            IMapper mapper)
        {
            _mealRepository = mealRepository;
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<MealResult> CreateMealAsync(int userId, int messId, CreateMealDto dto)
        {
            if (dto.MealDate == default(DateOnly))
            {
                return Fail("MealDate is required. Use the format yyyy-MM-dd.");
            }

            // Rule 1: meal counts can never be negative.
            string? problem = CheckAmounts(dto.Breakfast, dto.Lunch, dto.Dinner);
            if (problem != null)
            {
                return Fail(problem);
            }

            // Rule 2: one entry per member per day, otherwise the monthly total would double count.
            bool exists = await _mealRepository.ExistsAsync(messId, userId, dto.MealDate);
            if (exists)
            {
                return Fail("You already have a meal entry for this date.");
            }

            MealEntry meal = _mapper.Map<MealEntry>(dto);

            // Owner and mess come from the JWT; the total is calculated here so the client cannot fake it.
            meal.MessId = messId;
            meal.UserId = userId;
            meal.TotalMeals = dto.Breakfast + dto.Lunch + dto.Dinner;
            meal.CreatedAt = DateTime.UtcNow;

            await _mealRepository.AddMealAsync(meal);

            Dictionary<int, string> names = await LoadNamesAsync(messId);
            MealResult result = new MealResult();
            result.Success = true;
            result.Message = "Meal entry saved.";
            result.Meal = ToDto(meal, names);

            return result;
        }

        public async Task<MealResult> GetMealsAsync(int messId, string? month)
        {
            int year;
            int monthNumber;

            // A missing month means "this month", so the plain GET still returns something useful.
            if (string.IsNullOrWhiteSpace(month))
            {
                year = DateTime.UtcNow.Year;
                monthNumber = DateTime.UtcNow.Month;
            }
            else
            {
                DateTime parsed;
                bool valid = DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed);
                if (valid == false)
                {
                    return Fail("Month must look like 2026-12.");
                }

                year = parsed.Year;
                monthNumber = parsed.Month;
            }

            List<MealEntry> meals = await _mealRepository.GetMealsByMessAndMonthAsync(messId, year, monthNumber);
            Dictionary<int, string> names = await LoadNamesAsync(messId);

            MealResult result = new MealResult();
            result.Success = true;

            // Every member sees the whole mess, which keeps the log transparent.
            foreach (MealEntry meal in meals)
            {
                result.Meals.Add(ToDto(meal, names));
            }

            return result;
        }

        public async Task<MealResult> UpdateMealAsync(int userId, int messId, string role, int id, UpdateMealDto dto)
        {
            MealEntry? meal = await _mealRepository.GetMealByIdAsync(id, messId);
            if (meal == null)
            {
                return NotFoundResult("Meal entry not found.");
            }

            // A member edits only their own entry; the manager may correct anyone's.
            bool isManager = string.Equals(role, "MessManager", StringComparison.OrdinalIgnoreCase);
            if (isManager == false && meal.UserId != userId)
            {
                return ForbiddenResult("You can only update your own meal entry.");
            }

            string? problem = CheckAmounts(dto.Breakfast, dto.Lunch, dto.Dinner);
            if (problem != null)
            {
                return Fail(problem);
            }

            _mapper.Map(dto, meal);
            meal.TotalMeals = dto.Breakfast + dto.Lunch + dto.Dinner;

            await _mealRepository.UpdateMealAsync(meal);

            Dictionary<int, string> names = await LoadNamesAsync(messId);
            MealResult result = new MealResult();
            result.Success = true;
            result.Message = "Meal entry updated.";
            result.Meal = ToDto(meal, names);

            return result;
        }

        public async Task<MealResult> DeleteMealAsync(int messId, int id)
        {
            MealEntry? meal = await _mealRepository.GetMealByIdAsync(id, messId);
            if (meal == null)
            {
                return NotFoundResult("Meal entry not found.");
            }

            await _mealRepository.DeleteMealAsync(meal);

            MealResult result = new MealResult();
            result.Success = true;
            result.Message = "Meal entry deleted.";

            return result;
        }

        private static string? CheckAmounts(decimal breakfast, decimal lunch, decimal dinner)
        {
            if (breakfast < 0 || lunch < 0 || dinner < 0)
            {
                return "Breakfast, Lunch and Dinner cannot be negative.";
            }

            return null;
        }

        private async Task<Dictionary<int, string>> LoadNamesAsync(int messId)
        {
            // MealEntry stores only the user id, so one member query gives every name for the response.
            List<User> members = await _userRepository.GetMembersByMessIdAsync(messId);
            Dictionary<int, string> names = new Dictionary<int, string>();

            foreach (User member in members)
            {
                names[member.Id] = member.FullName;
            }

            return names;
        }

        private MealDto ToDto(MealEntry meal, Dictionary<int, string> names)
        {
            MealDto dto = _mapper.Map<MealDto>(meal);

            // A member who left the mess is no longer in the list, but their old meals still show.
            string? name;
            if (names.TryGetValue(meal.UserId, out name))
            {
                dto.UserName = name;
            }
            else
            {
                dto.UserName = "Former member";
            }

            return dto;
        }

        private static MealResult Fail(string message)
        {
            MealResult result = new MealResult();
            result.Success = false;
            result.Message = message;

            return result;
        }

        private static MealResult NotFoundResult(string message)
        {
            MealResult result = Fail(message);
            result.NotFound = true;

            return result;
        }

        private static MealResult ForbiddenResult(string message)
        {
            MealResult result = Fail(message);
            result.Forbidden = true;

            return result;
        }
    }
}
