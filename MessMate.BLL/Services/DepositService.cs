using AutoMapper;
using MessMate.BLL.DTOs.Bazar;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;

namespace MessMate.BLL.Services
{
    public class DepositService : IDepositService
    {
        private readonly IBazarRepository _bazarRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;

        public DepositService(
            IBazarRepository bazarRepository,
            IUserRepository userRepository,
            IMapper mapper)
        {
            _bazarRepository = bazarRepository;
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<DepositDto> CreateDepositAsync(int userId, int messId, CreateDepositDto dto)
        {
            MemberDeposit deposit = _mapper.Map<MemberDeposit>(dto);

            // The depositor and mess come from the JWT, never from the body.
            deposit.DepositDate = dto.DepositDate!.Value;
            deposit.MessId = messId;
            deposit.UserId = userId;

            // A manual deposit only counts after the manager confirms the cash was received.
            deposit.SourceType = "Manual";
            deposit.Status = "Pending";
            deposit.CreatedAt = DateTime.UtcNow;

            await _bazarRepository.AddDepositAsync(deposit);

            DepositDto result = await BuildDepositDtoAsync(deposit);
            return result;
        }

        public async Task<List<DepositDto>> GetDepositsAsync(int messId, int year, int month)
        {
            List<MemberDeposit> deposits = await _bazarRepository.GetDepositsByMessAndMonthAsync(messId, year, month);

            // One query for all names, instead of one query per row.
            Dictionary<int, string> names = await GetMemberNamesAsync(messId);

            List<DepositDto> result = new List<DepositDto>();
            foreach (MemberDeposit deposit in deposits)
            {
                DepositDto dto = _mapper.Map<DepositDto>(deposit);
                dto.UserName = "Unknown";

                // A member who left the mess is not in the list, so keep the fallback name.
                if (names.ContainsKey(deposit.UserId))
                {
                    dto.UserName = names[deposit.UserId];
                }

                result.Add(dto);
            }

            return result;
        }

        public async Task<DepositResult> ApproveDepositAsync(int depositId, int managerUserId, int messId)
        {
            MemberDeposit? deposit = await _bazarRepository.GetDepositByIdAsync(depositId, messId);
            if (deposit == null)
            {
                return NotFoundResult();
            }

            // Auto-credits are already approved, so this also stops them being approved twice.
            if (deposit.Status != "Pending")
            {
                return Fail("Only a pending deposit can be approved.");
            }

            deposit.Status = "Approved";
            deposit.ApprovedByUserId = managerUserId;
            await _bazarRepository.UpdateDepositAsync(deposit);

            DepositResult result = new DepositResult();
            result.Success = true;
            result.Message = "Deposit approved.";
            result.Deposit = await BuildDepositDtoAsync(deposit);
            return result;
        }

        private async Task<DepositDto> BuildDepositDtoAsync(MemberDeposit deposit)
        {
            DepositDto dto = _mapper.Map<DepositDto>(deposit);

            User? user = await _userRepository.GetByIdAsync(deposit.UserId);
            dto.UserName = "Unknown";
            if (user != null)
            {
                dto.UserName = user.FullName;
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

        private DepositResult Fail(string message)
        {
            DepositResult result = new DepositResult();
            result.Success = false;
            result.Message = message;
            return result;
        }

        private DepositResult NotFoundResult()
        {
            DepositResult result = new DepositResult();
            result.Success = false;
            result.NotFound = true;
            result.Message = "Deposit not found.";
            return result;
        }
    }
}