using System;
using System.Collections.Generic;
using System.Text;
using MessMate.DAL.Model;

namespace MessMate.DAL.Repositories
{
    public interface IUtilityBillRepository
    {
        Task<FixedUtilityBill> AddAsync(FixedUtilityBill bill);

        Task<List<FixedUtilityBill>> GetByMonthAsync(
            int messId, string month);

        Task<FixedUtilityBill?> GetByIdAsync(
            int messId, int id);

        Task SaveChangesAsync();

        Task DeleteAsync(FixedUtilityBill bill);
    }
}