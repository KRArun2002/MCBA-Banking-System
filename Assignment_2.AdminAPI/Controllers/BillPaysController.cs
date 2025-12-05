using Assignment_2.AdminAPI.DTOs;
using Assignment_2.AdminAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assignment_2.AdminAPI.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class BillPaysController : ControllerBase
{
    private readonly IBillPayRepository _repository;

    public BillPaysController(IBillPayRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BillPayDto>>> GetBillPays()
    {
        var billPays = await _repository.GetAllAsync();

        var billPayDtos = billPays.Select(b => new BillPayDto
        {
            BillPayID = b.BillPayID,
            AccountNumber = b.AccountNumber,
            PayeeID = b.PayeeID,
            PayeeName = b.Payee?.Name,
            Amount = b.Amount,
            ScheduleTimeUtc = b.ScheduleTimeUtc,
            Period = b.Period,
            IsBlocked = b.IsBlocked
        });

        return Ok(billPayDtos);
    }

    [HttpPost("{id}/block")]
    public async Task<IActionResult> BlockBillPay(int id)
    {
        var billPay = await _repository.BlockAsync(id);

        if (billPay == null)
            return NotFound();

        return NoContent();
    }

    [HttpPost("{id}/unblock")]
    public async Task<IActionResult> UnblockBillPay(int id)
    {
        var billPay = await _repository.UnblockAsync(id);

        if (billPay == null)
            return NotFound();

        return NoContent();
    }
}