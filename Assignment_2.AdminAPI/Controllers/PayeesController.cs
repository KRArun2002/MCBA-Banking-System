using Assignment_2.AdminAPI.DTOs;
using Assignment_2.AdminAPI.Repositories;
using Assignment_2.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assignment_2.AdminAPI.Controllers;

// [Authorize]
[Route("api/[controller]")]
[ApiController]
public class PayeesController : ControllerBase
{
    private readonly IPayeeRepository _repository;

    public PayeesController(IPayeeRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PayeeDto>>> GetPayees([FromQuery] string postcode = null)
    {
        var payees = string.IsNullOrEmpty(postcode)
            ? await _repository.GetAllAsync()
            : await _repository.GetByPostcodeAsync(postcode);

        var payeeDtos = payees.Select(p => new PayeeDto
        {
            PayeeID = p.PayeeID,
            Name = p.Name,
            Address = p.Address,
            City = p.City,
            State = p.State,
            Postcode = p.Postcode,
            Phone = p.Phone
        });

        return Ok(payeeDtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PayeeDto>> GetPayee(int id)
    {
        var payee = await _repository.GetByIdAsync(id);

        if (payee == null)
            return NotFound();

        var payeeDto = new PayeeDto
        {
            PayeeID = payee.PayeeID,
            Name = payee.Name,
            Address = payee.Address,
            City = payee.City,
            State = payee.State,
            Postcode = payee.Postcode,
            Phone = payee.Phone
        };

        return Ok(payeeDto);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdatePayee(int id, [FromBody] PayeeDto payeeDto)
    {
        if (id != payeeDto.PayeeID)
            return BadRequest();

        var existingPayee = await _repository.GetByIdAsync(id);
        if (existingPayee == null)
            return NotFound();

        existingPayee.Name = payeeDto.Name;
        existingPayee.Address = payeeDto.Address;
        existingPayee.City = payeeDto.City;
        existingPayee.State = payeeDto.State;
        existingPayee.Postcode = payeeDto.Postcode;
        existingPayee.Phone = payeeDto.Phone;

        await _repository.UpdateAsync(existingPayee);

        return NoContent();
    }
}