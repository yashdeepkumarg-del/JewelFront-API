using JewelFront.Application.DTOs;
using JewelFront.Application.Interfaces;
using JewelFront.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public class BranchesController : ControllerBase
{
    private readonly IJewelDbContext _db;

    public BranchesController(IJewelDbContext db)
    {
        _db = db;
    }

    [HttpGet("stores")]
    public async Task<ActionResult<IReadOnlyList<StoreDto>>> GetStores(CancellationToken ct)
    {
        var stores = await _db.Stores
            .Where(s => s.IsActive)
            .Select(s => new StoreDto(s.Id, s.Code, s.Name, s.GstNumber, s.Phone))
            .ToListAsync(ct);
        return Ok(stores);
    }

    [HttpGet("branches")]
    public async Task<ActionResult<IReadOnlyList<BranchDto>>> GetBranches(CancellationToken ct)
    {
        var branches = await _db.Branches
            .Where(b => b.IsActive)
            .OrderBy(b => b.Code)
            .Select(b => new BranchDto(b.Id, b.StoreId, b.Code, b.Name, b.City, b.Phone))
            .ToListAsync(ct);
        return Ok(branches);
    }

    [HttpGet("storage-locations")]
    public async Task<ActionResult<IReadOnlyList<StorageLocationDto>>> GetStorageLocations(
        [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = _db.StorageLocations.Where(l => l.IsActive);
        if (branchId.HasValue)
            query = query.Where(l => l.BranchId == branchId.Value);

        var items = await query
            .OrderBy(l => l.Type)
            .ThenBy(l => l.Code)
            .Select(l => new StorageLocationDto(
                l.Id, l.BranchId, l.Code, l.Name, l.Type, l.CustodianUserId,
                l.Pieces.Count(p => p.IsActive && p.Status != Domain.Enums.PieceStatus.Sold)))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost("storage-locations")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin")]
    public async Task<ActionResult<StorageLocationDto>> CreateStorageLocation(
        [FromBody] CreateStorageLocationRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _db.StorageLocations.AnyAsync(
            l => l.BranchId == request.BranchId && l.Code == code, ct);
        if (exists)
            return Conflict(new { message = $"Location code '{code}' already exists in this showroom." });

        var location = new StorageLocation
        {
            BranchId = request.BranchId,
            Code = code,
            Name = request.Name.Trim(),
            Type = request.Type,
            CustodianUserId = request.CustodianUserId
        };

        _db.StorageLocations.Add(location);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetStorageLocations), new { branchId = location.BranchId },
            new StorageLocationDto(location.Id, location.BranchId, location.Code, location.Name, location.Type, location.CustodianUserId, 0));
    }
}
