using Assignment_2.AdminPortal.Models;

namespace Assignment_2.AdminPortal.Services;

public interface IAdminApiService
{
    Task<string> LoginAsync(string username, string password);
    Task<List<PayeeViewModel>> GetPayeesAsync(string postcode = null);
    Task<PayeeViewModel> GetPayeeAsync(int id);
    Task<bool> UpdatePayeeAsync(PayeeViewModel payee);
    Task<List<BillPayViewModel>> GetBillPaysAsync();
    Task<bool> BlockBillPayAsync(int id);
    Task<bool> UnblockBillPayAsync(int id);
}