using AutoMapper;
using MessMate.BLL.DTOs.Bazar;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;

namespace MessMate.BLL.Services
{
    public class BazarService : IBazarService
    {
        private readonly IBazarRepository _bazarRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;

        public BazarService(
            IBazarRepository bazarRepository,
            IUserRepository userRepository,
            IMapper mapper)
        {
            _bazarRepository = bazarRepository;
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<BazarDto> CreateBazarAsync(int userId, int messId, CreateBazarDto dto)
        {
            BazarExpense bazar = _mapper.Map<BazarExpense>(dto);

            // Buyer and mess come from the JWT, never from the body, so nobody can add a bazar for someone else.
            bazar.ExpenseDate = dto.ExpenseDate!.Value;
            bazar.MessId = messId;
            bazar.BuyerUserId = userId;

            // Every bazar waits for the manager, so nobody can approve their own spending silently.
            bazar.Status = "Pending";
            bazar.CreatedAt = DateTime.UtcNow;

            await _bazarRepository.AddBazarAsync(bazar);

            BazarDto result = await BuildBazarDtoAsync(bazar);
            return result;
        }

        public async Task<List<BazarDto>> GetBazarsAsync(int messId, int year, int month)
        {
            List<BazarExpense> bazars = await _bazarRepository.GetBazarsByMessAndMonthAsync(messId, year, month);

            // One query for all names, instead of one query per row.
            Dictionary<int, string> names = await GetMemberNamesAsync(messId);

            List<BazarDto> result = new List<BazarDto>();
            foreach (BazarExpense bazar in bazars)
            {
                BazarDto dto = _mapper.Map<BazarDto>(bazar);
                dto.BuyerName = "Unknown";

                // A member who left the mess is not in the list, so keep the fallback name.
                if (names.ContainsKey(bazar.BuyerUserId))
                {
                    dto.BuyerName = names[bazar.BuyerUserId];
                }

                result.Add(dto);
            }

            return result;
        }

        public async Task<BazarResult> ApproveBazarAsync(int bazarId, int managerUserId, int messId)
        {
            BazarExpense? bazar = await _bazarRepository.GetBazarByIdAsync(bazarId, messId);
            if (bazar == null)
            {
                return NotFoundResult();
            }

            // Only a pending bazar can be approved, so a second click can never credit a deposit twice.
            if (bazar.Status != "Pending")
            {
                return Fail("Only a pending bazar can be approved.");
            }

            bazar.Status = "Approved";
            bazar.ApprovedByUserId = managerUserId;

            MemberDeposit? autoDeposit = null;

            // The buyer paid from their own pocket, so the mess owes them: credit it as an approved deposit.
            if (bazar.PaidFrom == "PersonalPocket")
            {
                autoDeposit = new MemberDeposit();
                autoDeposit.MessId = bazar.MessId;
                autoDeposit.UserId = bazar.BuyerUserId;
                autoDeposit.Amount = bazar.Amount;
                autoDeposit.DepositDate = bazar.ExpenseDate;
                autoDeposit.SourceType = "AutoFromPersonalBazar";
                autoDeposit.RelatedBazarExpenseId = bazar.Id;
                autoDeposit.Status = "Approved";
                autoDeposit.ApprovedByUserId = managerUserId;
                autoDeposit.Note = "Auto-credit from Bazar #" + bazar.Id;
                autoDeposit.CreatedAt = DateTime.UtcNow;
            }

            // The bazar and its deposit are saved in one go, so one can never exist without the other.
            // The conditional update returns false when a concurrent request approved it first.
            bool approved = await _bazarRepository.ApproveBazarAsync(bazar, autoDeposit);
            if (approved == false)
            {
                return Fail("Only a pending bazar can be approved.");
            }

            BazarResult result = new BazarResult();
            result.Success = true;
            result.Message = "Bazar approved.";
            result.Bazar = await BuildBazarDtoAsync(bazar);
            return result;
        }

        public async Task<BazarResult> RejectBazarAsync(int bazarId, int managerUserId, int messId)
        {
            BazarExpense? bazar = await _bazarRepository.GetBazarByIdAsync(bazarId, messId);
            if (bazar == null)
            {
                return NotFoundResult();
            }

            if (bazar.Status != "Pending")
            {
                return Fail("Only a pending bazar can be rejected.");
            }

            bazar.Status = "Rejected";
            await _bazarRepository.UpdateBazarAsync(bazar);

            BazarResult result = new BazarResult();
            result.Success = true;
            result.Message = "Bazar rejected.";
            result.Bazar = await BuildBazarDtoAsync(bazar);
            return result;
        }

        private async Task<BazarDto> BuildBazarDtoAsync(BazarExpense bazar)
        {
            BazarDto dto = _mapper.Map<BazarDto>(bazar);

            User? buyer = await _userRepository.GetByIdAsync(bazar.BuyerUserId);
            dto.BuyerName = "Unknown";
            if (buyer != null)
            {
                dto.BuyerName = buyer.FullName;
            }

            return dto;
        }

        private async Task<Dictionary<int, string>> GetMemberNamesAsync(int messId)
        {
            List<User> members = await _userRepository.GetMembersByMessIdAsync(messId);

            Dictionary<int, string> names = new Dictionary<int, string>();
            foreach (User member in members)
            {
                names[member.Id] = member.FullName;
            }

            return names;
        }

        private BazarResult Fail(string message)
        {
            BazarResult result = new BazarResult();
            result.Success = false;
            result.Message = message;
            return result;
        }

        private BazarResult NotFoundResult()
        {
            BazarResult result = new BazarResult();
            result.Success = false;
            result.NotFound = true;
            result.Message = "Bazar not found.";
            return result;
        }
    }
}