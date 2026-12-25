using System.Security.Claims;
using JewelFront.Application.DTOs;
using JewelFront.Application.Interfaces;
using JewelFront.Application.Services;
using JewelFront.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1/rates")]
[Authorize]
public class MetalRatesController : ControllerBase
{
    private readonly IJewelDbContext _db;
    private readonly IJewelPricingCalculator _pricing;

    public MetalRatesController(IJewelDbContext db, IJewelPricingCalculator pricing)
    {
        _db = db;
        _pricing = pricing;
    }

    [HttpGet("current")]
    public async Task<ActionResult<IReadOnlyList<MetalRateDto>>> GetCurrent([FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = _db.MetalRates.Include(r => r.Branch).Where(r => r.IsActive && r.IsCurrent);
        if (branchId.HasValue)
            query = query.Where(r => r.BranchId == branchId.Value);

        var rates = await query
            .OrderBy(r => r.MetalType)
            .ThenByDescending(r => r.RatePerGram)
            .Select(r => new MetalRateDto(
                r.Id, r.BranchId, r.Branch.Name, r.MetalType, r.Purity, r.RatePerGram, r.EffectiveFromUtc, r.IsCurrent))
            .ToListAsync(ct);

        return Ok(rates);
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<MetalRateDto>>> GetHistory([FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = _db.MetalRates.Include(r => r.Branch).Where(r => r.IsActive);
        if (branchId.HasValue)
            query = query.Where(r => r.BranchId == branchId.Value);

        var rates = await query
            .OrderByDescending(r => r.EffectiveFromUtc)
            .Take(100)
            .Select(r => new MetalRateDto(
                r.Id, r.BranchId, r.Branch.Name, r.MetalType, r.Purity, r.RatePerGram, r.EffectiveFromUtc, r.IsCurrent))
            .ToListAsync(ct);

        return Ok(rates);
    }

    [HttpPost]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin")]
    public async Task<ActionResult<MetalRateDto>> UpsertRate([FromBody] UpsertMetalRateRequest request, CancellationToken ct)
    {
        if (request.RatePerGram <= 0)
            return BadRequest(new { message = "RatePerGram must be greater than zero." });

        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId && b.IsActive, ct);
        if (branch is null)
            return NotFound(new { message = "Showroom not found." });

        var purity = request.Purity.Trim().ToUpperInvariant();
        var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;

        var previous = await _db.MetalRates
            .Where(r => r.BranchId == request.BranchId && r.MetalType == request.MetalType && r.Purity == purity && r.IsCurrent)
            .ToListAsync(ct);

        foreach (var prev in previous)
        {
            prev.IsCurrent = false;
            prev.UpdatedAtUtc = DateTime.UtcNow;
        }

        var rate = new MetalRate
        {
            StoreId = branch.StoreId,
            BranchId = branch.Id,
            MetalType = request.MetalType,
            Purity = purity,
            RatePerGram = Math.Round(request.RatePerGram, 2),
            EffectiveFromUtc = DateTime.UtcNow,
            UpdatedByUserId = userId,
            IsCurrent = true
        };

        _db.MetalRates.Add(rate);
        await _db.SaveChangesAsync(ct);

        return Ok(new MetalRateDto(
            rate.Id, rate.BranchId, branch.Name, rate.MetalType, rate.Purity, rate.RatePerGram, rate.EffectiveFromUtc, rate.IsCurrent));
    }

    [HttpPost("preview-price")]
    public ActionResult<PriceBreakdownDto> PreviewPrice([FromBody] CalculatePricePreviewRequest req)
    {
        var result = _pricing.CalculatePiecePrice(
            req.GrossWeightGrams, req.StoneWeightGrams, req.RatePerGram,
            req.MakingChargeType, req.MakingChargeValue, req.StoneValuation,
            req.DiscountAmount, req.GstPercent);
        return Ok(result);
    }

    [HttpPost("old-gold-calc")]
    public ActionResult<OldGoldCalculationDto> CalculateOldGold([FromBody] CalculateOldGoldRequest req)
    {
        var result = _pricing.CalculateOldGold(req.GrossWeightGrams, req.PurityPercent, req.ExchangeRatePerGram);
        return Ok(result);
    }
}
