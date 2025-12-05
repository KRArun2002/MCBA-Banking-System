using Assignment_2.Models;

namespace Assignment_2.AdminAPI.Repositories;

public interface IBillPayRepository
{
    Task<IEnumerable<BillPay>> GetAllAsync();
    Task<BillPay> GetByIdAsync(int id);
    Task<BillPay> BlockAsync(int id);
    Task<BillPay> UnblockAsync(int id);
}