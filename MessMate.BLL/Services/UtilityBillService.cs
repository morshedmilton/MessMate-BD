using System.Globalization;
using AutoMapper;
using MessMate.BLL.DTOs.Billing;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;

namespace MessMate.BLL.Services
{
    public class UtilityBillService : IUtilityBillService
    {
        private readonly IUtilityBillRepository _repository;
        private readonly IMapper _mapper;

        public UtilityBillService(
            IUtilityBillRepository repository,
            IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<UtilityBillDto> CreateAsync(
            int messId, int userId, CreateUtilityBillDto dto)
        {
            ValidateMonth(dto.Month);
            ValidateBill(dto.Category, dto.Amount);

            var bill = _mapper.Map<FixedUtilityBill>(dto);

            bill.MessId = messId;
            bill.AddedByUserId = userId;
            bill.CreatedAt = DateTime.UtcNow;

            var savedBill = await _repository.AddAsync(bill);

            var result = _mapper.Map<UtilityBillDto>(savedBill);

            return result;
        }

        public async Task<List<UtilityBillDto>> GetByMonthAsync(
            int messId, string month)
        {
            ValidateMonth(month);

            var bills = await _repository.GetByMonthAsync(
                messId, month);

            var result = _mapper.Map<List<UtilityBillDto>>(bills);

            return result;
        }

        public async Task<UtilityBillDto?> UpdateAsync(
            int messId, int id, UpdateUtilityBillDto dto)
        {
            ValidateBill(dto.Category, dto.Amount);

            var bill = await _repository.GetByIdAsync(messId, id);

            UtilityBillDto? result = null;

            if (bill != null)
            {
                _mapper.Map(dto, bill);

                await _repository.SaveChangesAsync();

                result = _mapper.Map<UtilityBillDto>(bill);
            }

            return result;
        }

        public async Task<bool> DeleteAsync(int messId, int id)
        {
            var bill = await _repository.GetByIdAsync(messId, id);

            bool deleted = false;

            if (bill != null)
            {
                await _repository.DeleteAsync(bill);
                deleted = true;
            }

            return deleted;
        }

        private static void ValidateMonth(string month)
        {
            bool valid = DateOnly.TryParseExact(
                month + "-01",
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly date);

            if (!valid || month == "9999-12")
            {
                throw new ArgumentException(
                    "Month must be a valid YYYY-MM value.");
            }
        }

        private static void ValidateBill(
            string category, decimal amount)
        {
            string[] allowedCategories =
            {
                "Rent", "Gas", "Electricity",
                "Maid", "Wifi", "Other"
            };

            if (!allowedCategories.Contains(category))
            {
                throw new ArgumentException(
                    "Invalid utility bill category.");
            }

            if (amount <= 0 ||
                amount > 9999999999999999.99m ||
                decimal.Round(amount, 2) != amount)
            {
                throw new ArgumentException(
                    "Amount must be positive and valid to two decimal places.");
            }
        }
    }
}