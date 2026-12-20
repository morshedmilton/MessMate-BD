using System.Globalization;
using AutoMapper;
using MessMate.BLL.DTOs.Billing;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;

namespace MessMate.BLL.Services
{
    public class StatementService : IStatementService
    {
        private readonly IStatementRepository _repository;
        private readonly IUtilityBillRepository _utilityRepository;
        private readonly IMapper _mapper;

        public StatementService(
            IStatementRepository repository,
            IUtilityBillRepository utilityRepository,
            IMapper mapper)
        {
            _repository = repository;
            _utilityRepository = utilityRepository;
            _mapper = mapper;
        }

        public async Task<List<MonthlyStatementDto>> GenerateAsync(
            int messId, string month)
        {
            DateOnly startDate = GetMonthStart(month);
            DateOnly endDate = startDate.AddMonths(1);

            var members = await _repository.GetMembersAsync(messId);

            members = members.OrderBy(u => u.Id).ToList();

            if (members.Count == 0)
            {
                throw new InvalidOperationException(
                    "No mess members found.");
            }

            var meals = await _repository.GetMealsAsync(
                messId, startDate, endDate);

            var bazar = await _repository.GetApprovedBazarAsync(
                messId, startDate, endDate);

            var deposits = await _repository.GetApprovedDepositsAsync(
                messId, startDate, endDate);

            var bills = await _utilityRepository.GetByMonthAsync(
                messId, month);

            var memberIds = members.Select(u => u.Id).ToList();

            if (meals.Any(m => !memberIds.Contains(m.UserId)) ||
                deposits.Any(d => !memberIds.Contains(d.UserId)))
            {
                throw new InvalidOperationException(
                    "Monthly records contain former mess members.");
            }

            decimal totalMeals = meals.Sum(m => m.TotalMeals);
            decimal totalBazar = bazar.Sum(b => b.Amount);
            decimal totalUtility = bills.Sum(b => b.Amount);

            decimal mealRate = 0;

            if (totalMeals > 0)
            {
                mealRate = totalBazar / totalMeals;
            }
            else if (totalBazar > 0)
            {
                throw new InvalidOperationException(
                    "Cannot distribute bazar expenses without meals.");
            }

            var statements = new List<MonthlyStatement>();

            decimal mealsSoFar = 0;
            decimal allocatedMealCost = 0;
            decimal allocatedUtility = 0;

            int processedMembers = 0;
            DateTime generatedAt = DateTime.UtcNow;

            foreach (var member in members)
            {
                decimal userMeals = meals
                    .Where(m => m.UserId == member.Id)
                    .Sum(m => m.TotalMeals);

                decimal userDeposit = deposits
                    .Where(d => d.UserId == member.Id)
                    .Sum(d => d.Amount);

                // Allocate costs without losing money through rounding.
                mealsSoFar += userMeals;
                processedMembers++;

                decimal cumulativeMealCost = RoundMoney(
                    mealsSoFar * mealRate);

                decimal mealCost = cumulativeMealCost
                    - allocatedMealCost;

                allocatedMealCost = cumulativeMealCost;

                decimal cumulativeUtility = RoundMoney(
                    totalUtility * processedMembers / members.Count);

                decimal utilityShare = cumulativeUtility
                    - allocatedUtility;

                allocatedUtility = cumulativeUtility;

                decimal finalBalance = userDeposit
                    - (mealCost + utilityShare);

                var statement = new MonthlyStatement
                {
                    MessId = messId,
                    UserId = member.Id,
                    Month = month,
                    TotalMeals = userMeals,
                    MealRate = RoundMoney(mealRate),
                    MealCost = mealCost,
                    UtilityShare = utilityShare,
                    TotalDeposit = userDeposit,
                    FinalBalance = finalBalance,
                    GeneratedAt = generatedAt
                };

                statements.Add(statement);
            }

            await _repository.ReplaceStatementsAsync(
                messId, month, statements);

            var result = await GetByMonthAsync(messId, month);

            return result;
        }

        public async Task<List<MonthlyStatementDto>> GetByMonthAsync(
            int messId, string month)
        {
            GetMonthStart(month);

            var statements = await _repository.GetByMonthAsync(
                messId, month);

            var members = await _repository.GetMembersAsync(messId);

            var result = _mapper.Map<List<MonthlyStatementDto>>(
                statements);

            foreach (var statement in result)
            {
                var member = members.FirstOrDefault(
                    u => u.Id == statement.UserId);

                if (member != null)
                {
                    statement.MemberName = member.FullName;
                }
            }

            return result;
        }

        public async Task<MonthlyStatementDto?> GetMyStatementAsync(
            int messId, int userId, string month)
        {
            GetMonthStart(month);

            var statement = await _repository.GetMyStatementAsync(
                messId, userId, month);

            MonthlyStatementDto? result = null;

            if (statement != null)
            {
                result = _mapper.Map<MonthlyStatementDto>(statement);

                var members = await _repository.GetMembersAsync(messId);

                var member = members.FirstOrDefault(u => u.Id == userId);

                if (member != null)
                {
                    result.MemberName = member.FullName;
                }
            }

            return result;
        }

        private static DateOnly GetMonthStart(string month)
        {
            bool valid = DateOnly.TryParseExact(
                month + "-01",
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly startDate);

            if (!valid || month == "9999-12")
            {
                throw new ArgumentException(
                    "Month must be a valid YYYY-MM value.");
            }

            return startDate;
        }

        private static decimal RoundMoney(decimal amount)
        {
            decimal result = Math.Round(
                amount, 2, MidpointRounding.AwayFromZero);

            return result;
        }
    }
}