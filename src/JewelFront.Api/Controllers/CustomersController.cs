using System.Security.Claims;
using JewelFront.Application.DTOs;
using JewelFront.Application.Interfaces;
using JewelFront.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1/customers")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly IJewelDbContext _db;

    public CustomersController(IJewelDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll([FromQuery] string? search, CancellationToken ct)
    {
        var query = _db.Customers.Where(c => c.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c =>
                c.FullName.ToLower().Contains(term) ||
                c.Phone.Contains(term));
        }

        var list = await query
            .OrderBy(c => c.FullName)
            .Take(100)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.Phone, c.Email, c.PanNumber, c.Address))
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpPost]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin,CounterCashier")]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CreateCustomerRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Phone))
            return BadRequest(new { message = "FullName and Phone are required." });

        var storeIdClaim = User.FindFirstValue("store_id");
        var storeId = Guid.TryParse(storeIdClaim, out var sid)
            ? sid
            : await _db.Stores.Select(s => s.Id).FirstAsync(ct);

        var customer = new Customer
        {
            StoreId = storeId,
            FullName = request.FullName.Trim(),
            Phone = request.Phone.Trim(),
            Email = request.Email?.Trim(),
            PanNumber = request.PanNumber?.Trim().ToUpperInvariant(),
            Address = request.Address?.Trim()
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAll), new { search = customer.Phone },
            new CustomerDto(customer.Id, customer.FullName, customer.Phone, customer.Email, customer.PanNumber, customer.Address));
    }
}
