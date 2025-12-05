using Assignment_2.Data;
using Assignment_2.Models;
using Microsoft.EntityFrameworkCore;

namespace Assignment_2.AdminAPI.Repositories;

public class PayeeRepository : IPayeeRepository
{
    private readonly McbaContext _context;

    public PayeeRepository(McbaContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Payee>> GetAllAsync()
    {
        return await _context.Payees.ToListAsync();
    }

    public async Task<IEnumerable<Payee>> GetByPostcodeAsync(string postcode)
    {
        return await _context.Payees
            .Where(p => p.Postcode == postcode)
            .ToListAsync();
    }

    public async Task<Payee> GetByIdAsync(int id)
    {
        return await _context.Payees.FindAsync(id);
    }

    public async Task<Payee> UpdateAsync(Payee payee)
    {
        _context.Payees.Update(payee);
        await _context.SaveChangesAsync();
        return payee;
    }
}