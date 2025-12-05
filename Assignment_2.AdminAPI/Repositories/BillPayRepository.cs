using Assignment_2.Data;
using Assignment_2.Models;
using Microsoft.EntityFrameworkCore;

namespace Assignment_2.AdminAPI.Repositories;

public class BillPayRepository : IBillPayRepository
{
    private readonly McbaContext _context;

    public BillPayRepository(McbaContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<BillPay>> GetAllAsync()
    {
        return await _context.BillPays
            .Include(b => b.Payee)
            .ToListAsync();
    }

    public async Task<BillPay> GetByIdAsync(int id)
    {
        return await _context.BillPays
            .Include(b => b.Payee)
            .FirstOrDefaultAsync(b => b.BillPayID == id);
    }

    public async Task<BillPay> BlockAsync(int id)
    {
        var billPay = await _context.BillPays.FindAsync(id);
        if (billPay != null)
        {
            billPay.IsBlocked = true;
            await _context.SaveChangesAsync();
        }
        return billPay;
    }

    public async Task<BillPay> UnblockAsync(int id)
    {
        var billPay = await _context.BillPays.FindAsync(id);
        if (billPay != null)
        {
            billPay.IsBlocked = false;
            await _context.SaveChangesAsync();
        }
        return billPay;
    }
}