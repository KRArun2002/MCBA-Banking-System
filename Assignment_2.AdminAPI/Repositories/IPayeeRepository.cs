using Assignment_2.Models;

namespace Assignment_2.AdminAPI.Repositories;

public interface IPayeeRepository
{
    Task<IEnumerable<Payee>> GetAllAsync();
    Task<IEnumerable<Payee>> GetByPostcodeAsync(string postcode);
    Task<Payee> GetByIdAsync(int id);
    Task<Payee> UpdateAsync(Payee payee);
}