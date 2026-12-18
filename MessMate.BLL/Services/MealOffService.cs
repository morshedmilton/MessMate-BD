using AutoMapper;
using MessMate.BLL.DTOs.Meal;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;

namespace MessMate.BLL.Services
{
    // Same shape as MealResult, but carrying meal-off requests.
    public class MealOffResult
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public bool NotFound { get; set; }

        public MealOffDto? Request { get; set; }

        public List<MealOffDto> Requests { get; set; } = new List<MealOffDto>();
    }

    public class MealOffService : IMealOffService
    {
        private readonly IMealOffRepository _mealOffRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;

        public MealOffService(
            IMealOffRepository mealOffRepository,
            IUserRepository userRepository,
            IMapper mapper)
        {
            _mealOffRepository = mealOffRepository;
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<MealOffResult> CreateMealOffAsync(int userId, int messId, CreateMealOffDto dto)
        {
            if (dto.FromDate == default(DateOnly) || dto.ToDate == default(DateOnly))
            {
                return Fail("FromDate and ToDate are required. Use the format yyyy-MM-dd.");
            }

            // Rule 3: the break cannot end before it starts.
            if (dto.ToDate < dto.FromDate)
            {
                return Fail("ToDate must be the same as or after FromDate.");
            }

            MealOffRequest request = _mapper.Map<MealOffRequest>(dto);

            // A new request always waits for the manager; the member and mess come from the JWT.
            request.MessId = messId;
            request.UserId = userId;
            request.Status = "Pending";

            await _mealOffRepository.AddMealOffAsync(request);

            Dictionary<int, string> names = await LoadNamesAsync(messId);
            MealOffResult result = new MealOffResult();
            result.Success = true;
            result.Message = "Meal off request submitted.";
            result.Request = ToDto(request, names);

            return result;
        }

        public async Task<MealOffResult> GetMealOffsAsync(int messId)
        {
            List<MealOffRequest> requests = await _mealOffRepository.GetMealOffsByMessAsync(messId);
            Dictionary<int, string> names = await LoadNamesAsync(messId);

            MealOffResult result = new MealOffResult();
            result.Success = true;

            foreach (MealOffRequest request in requests)
            {
                result.Requests.Add(ToDto(request, names));
            }

            return result;
        }

        public async Task<MealOffResult> ReviewMealOffAsync(int managerUserId, int messId, int id, ReviewMealOffDto dto)
        {
            // Only these two decisions exist; anything else is a typo from the client.
            string status = dto.Status.Trim();
            if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                status = "Approved";
            }
            else if (string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                status = "Rejected";
            }
            else
            {
                return Fail("Status must be Approved or Rejected.");
            }

            MealOffRequest? request = await _mealOffRepository.GetMealOffByIdAsync(id, messId);
            if (request == null)
            {
                MealOffResult notFound = Fail("Meal off request not found.");
                notFound.NotFound = true;
                return notFound;
            }

            // A decided request stays decided, so the history cannot be rewritten by a second call.
            if (request.Status != "Pending")
            {
                return Fail("This request has already been " + request.Status.ToLower() + ".");
            }

            request.Status = status;
            request.ReviewedByUserId = managerUserId;
            request.ReviewedAt = DateTime.UtcNow;

            await _mealOffRepository.UpdateMealOffAsync(request);

            Dictionary<int, string> names = await LoadNamesAsync(messId);
            MealOffResult result = new MealOffResult();
            result.Success = true;
            result.Message = "Meal off request " + status.ToLower() + ".";
            result.Request = ToDto(request, names);

            return result;
        }

        private async Task<Dictionary<int, string>> LoadNamesAsync(int messId)
        {
            List<User> members = await _userRepository.GetMembersByMessIdAsync(messId);
            Dictionary<int, string> names = new Dictionary<int, string>();

            foreach (User member in members)
            {
                names[member.Id] = member.FullName;
            }

            return names;
        }

        private MealOffDto ToDto(MealOffRequest request, Dictionary<int, string> names)
        {
            MealOffDto dto = _mapper.Map<MealOffDto>(request);

            string? name;
            if (names.TryGetValue(request.UserId, out name))
            {
                dto.UserName = name;
            }
            else
            {
                dto.UserName = "Former member";
            }

            return dto;
        }

        private static MealOffResult Fail(string message)
        {
            MealOffResult result = new MealOffResult();
            result.Success = false;
            result.Message = message;

            return result;
        }
    }
}
