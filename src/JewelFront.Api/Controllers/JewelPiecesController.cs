using System.Security.Claims;
using JewelFront.Application.DTOs;
using JewelFront.Application.Interfaces;
using JewelFront.Application.Services;
using JewelFront.Domain.Entities;
using JewelFront.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1/pieces")]
[Authorize]
public class JewelPiecesController : ControllerBase
{
    private readonly IJewelDbContext _db;
    private readonly IJewelPricingCalculator _pricing;
    private readonly IRfidRealtimeNotifier _notifier;

    public JewelPiecesController(
        IJewelDbContext db,
        IJewelPricingCalculator pricing,
        IRfidRealtimeNotifier notifier)
    {
        _db = db;
        _pricing = pricing;
        _notifier = notifier;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<JewelPieceDto>>> GetPieces(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? storageLocationId,
        [FromQuery] PieceStatus? status,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var query = _db.JewelPieces
            .Include(p => p.Design).ThenInclude(d => d.Category)
            .Include(p => p.StorageLocation)
            .Where(p => p.IsActive);

        if (branchId.HasValue) query = query.Where(p => p.BranchId == branchId.Value);
        if (storageLocationId.HasValue) query = query.Where(p => p.StorageLocationId == storageLocationId.Value);
        if (status.HasValue) query = query.Where(p => p.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(p =>
                p.TagCode.ToUpper().Contains(term) ||
                p.RfidEpc.ToUpper().Contains(term) ||
                (p.HuidCode != null && p.HuidCode.ToUpper().Contains(term)) ||
                p.Design.Name.ToUpper().Contains(term));
        }

        var pieces = await query.OrderBy(p => p.TagCode).Take(500).ToListAsync(ct);
        var rateMap = await LoadCurrentRatesAsync(branchId, ct);

        return Ok(pieces.Select(p => MapDto(p, rateMap)).ToList());
    }

    [HttpGet("by-epc/{epc}")]
    public async Task<ActionResult<JewelPieceDto>> GetByEpc(string epc, CancellationToken ct)
    {
        var normalized = epc.Trim().ToUpperInvariant();
        var piece = await _db.JewelPieces
            .Include(p => p.Design).ThenInclude(d => d.Category)
            .Include(p => p.StorageLocation)
            .FirstOrDefaultAsync(p => p.IsActive && p.RfidEpc.ToUpper() == normalized, ct);

        if (piece is null) return NotFound(new { message = $"No piece found for EPC '{normalized}'." });

        var rateMap = await LoadCurrentRatesAsync(piece.BranchId, ct);
        return Ok(MapDto(piece, rateMap));
    }

    [HttpGet("check-epc/{epc}")]
    public async Task<ActionResult<CheckEpcResponse>> CheckEpc(string epc, CancellationToken ct)
    {
        var normalized = epc.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
            return BadRequest(new { message = "EPC cannot be empty." });

        var existing = await _db.JewelPieces
            .Include(p => p.Design)
            .Include(p => p.StorageLocation)
            .FirstOrDefaultAsync(p => p.RfidEpc.ToUpper() == normalized, ct);

        if (existing is null)
            return Ok(new CheckEpcResponse(normalized, true, null, null, null, null, null));

        return Ok(new CheckEpcResponse(
            normalized,
            false,
            existing.Id,
            existing.TagCode,
            existing.Design.Name,
            existing.Status,
            existing.StorageLocation.Code));
    }

    [HttpPost("batch-resolve")]
    public async Task<ActionResult<BatchResolveEpcResponse>> BatchResolve(
        [FromBody] BatchResolveEpcRequest request, CancellationToken ct)
    {
        var epcs = request.Epcs
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (epcs.Count == 0)
            return Ok(new BatchResolveEpcResponse(Array.Empty<JewelPieceDto>(), Array.Empty<string>()));

        var pieces = await _db.JewelPieces
            .Include(p => p.Design).ThenInclude(d => d.Category)
            .Include(p => p.StorageLocation)
            .Where(p => p.IsActive && p.BranchId == request.BranchId && epcs.Contains(p.RfidEpc.ToUpper()))
            .ToListAsync(ct);

        var matchedSet = pieces.Select(p => p.RfidEpc.ToUpperInvariant()).ToHashSet();
        var unknown = epcs.Where(e => !matchedSet.Contains(e)).ToList();
        var rateMap = await LoadCurrentRatesAsync(request.BranchId, ct);

        await _notifier.BroadcastTagScannedAsync(request.BranchId, new
        {
            count = pieces.Count,
            epcs = matchedSet,
            utc = DateTime.UtcNow
        }, ct);

        return Ok(new BatchResolveEpcResponse(pieces.Select(p => MapDto(p, rateMap)).ToList(), unknown));
    }

    [HttpPost]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin")]
    public async Task<ActionResult<JewelPieceDto>> Create([FromBody] CreateJewelPieceRequest request, CancellationToken ct)
    {
        var epc = request.RfidEpc.Trim().ToUpperInvariant();
        var tag = request.TagCode.Trim().ToUpperInvariant();
        var huid = string.IsNullOrWhiteSpace(request.HuidCode) ? null : request.HuidCode.Trim().ToUpperInvariant();

        if (request.GrossWeightGrams <= 0 || request.StoneWeightGrams < 0 || request.StoneWeightGrams > request.GrossWeightGrams)
            return BadRequest(new { message = "Invalid gross/stone weight values." });

        if (await _db.JewelPieces.AnyAsync(p => p.RfidEpc == epc, ct))
            return Conflict(new { message = $"RFID EPC '{epc}' is already enrolled." });
        if (await _db.JewelPieces.AnyAsync(p => p.TagCode == tag, ct))
            return Conflict(new { message = $"Tag code '{tag}' already exists." });
        if (huid != null && await _db.JewelPieces.AnyAsync(p => p.HuidCode == huid, ct))
            return Conflict(new { message = $"HUID '{huid}' is already enrolled." });

        var design = await _db.JewelDesigns.Include(d => d.Category).FirstOrDefaultAsync(d => d.Id == request.DesignId, ct);
        if (design is null) return NotFound(new { message = "Design not found." });

        var location = await _db.StorageLocations.FirstOrDefaultAsync(l => l.Id == request.StorageLocationId && l.BranchId == request.BranchId, ct);
        if (location is null) return NotFound(new { message = "Storage location not found in the selected showroom." });

        var piece = new JewelPiece
        {
            DesignId = design.Id,
            BranchId = request.BranchId,
            StorageLocationId = location.Id,
            TagCode = tag,
            RfidEpc = epc,
            RfidTid = request.RfidTid?.Trim().ToUpperInvariant(),
            HuidCode = huid,
            MetalType = request.MetalType,
            Purity = request.Purity.Trim().ToUpperInvariant(),
            GrossWeightGrams = Math.Round(request.GrossWeightGrams, 3),
            StoneWeightGrams = Math.Round(request.StoneWeightGrams, 3),
            NetWeightGrams = Math.Round(request.GrossWeightGrams - request.StoneWeightGrams, 3),
            MakingChargeType = request.MakingChargeType,
            MakingChargeValue = Math.Round(request.MakingChargeValue, 2),
            StoneValuation = Math.Round(request.StoneValuation, 2),
            CertNumber = request.CertNumber?.Trim(),
            Description = request.Description?.Trim(),
            Status = request.Status,
            LastSeenAtUtc = DateTime.UtcNow,
            LastSeenDeviceId = "WEB-ENROLL"
        };

        _db.JewelPieces.Add(piece);
        _db.PieceCustodyLogs.Add(new PieceCustodyLog
        {
            Piece = piece,
            ToLocationId = location.Id,
            Action = CustodyAction.TagIn,
            PerformedByUserId = CurrentUserId(),
            DeviceId = "WEB-ENROLL",
            Notes = "Initial tag enrollment"
        });

        await _db.SaveChangesAsync(ct);

        piece.Design = design;
        piece.StorageLocation = location;
        var rateMap = await LoadCurrentRatesAsync(piece.BranchId, ct);

        return CreatedAtAction(nameof(GetByEpc), new { epc = piece.RfidEpc }, MapDto(piece, rateMap));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin")]
    public async Task<ActionResult<JewelPieceDto>> Update(Guid id, [FromBody] UpdateJewelPieceRequest request, CancellationToken ct)
    {
        var piece = await _db.JewelPieces
            .Include(p => p.Design).ThenInclude(d => d.Category)
            .Include(p => p.StorageLocation)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive, ct);

        if (piece is null) return NotFound();
        if (request.GrossWeightGrams <= 0 || request.StoneWeightGrams < 0 || request.StoneWeightGrams > request.GrossWeightGrams)
            return BadRequest(new { message = "Invalid gross/stone weight values." });

        piece.HuidCode = string.IsNullOrWhiteSpace(request.HuidCode) ? null : request.HuidCode.Trim().ToUpperInvariant();
        piece.GrossWeightGrams = Math.Round(request.GrossWeightGrams, 3);
        piece.StoneWeightGrams = Math.Round(request.StoneWeightGrams, 3);
        piece.NetWeightGrams = Math.Round(request.GrossWeightGrams - request.StoneWeightGrams, 3);
        piece.MakingChargeType = request.MakingChargeType;
        piece.MakingChargeValue = Math.Round(request.MakingChargeValue, 2);
        piece.StoneValuation = Math.Round(request.StoneValuation, 2);
        piece.CertNumber = request.CertNumber?.Trim();
        piece.Description = request.Description?.Trim();
        piece.Status = request.Status;
        piece.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        var rateMap = await LoadCurrentRatesAsync(piece.BranchId, ct);
        return Ok(MapDto(piece, rateMap));
    }

    [HttpPost("{id:guid}/transfer")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin,VaultAuditOperator")]
    public async Task<ActionResult<JewelPieceDto>> Transfer(Guid id, [FromBody] TransferPieceRequest request, CancellationToken ct)
    {
        var piece = await _db.JewelPieces
            .Include(p => p.Design).ThenInclude(d => d.Category)
            .Include(p => p.StorageLocation)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive, ct);

        if (piece is null) return NotFound(new { message = "Piece not found." });
        if (piece.Status == PieceStatus.Sold)
            return BadRequest(new { message = "Sold pieces cannot be transferred between trays/vaults." });

        var target = await _db.StorageLocations.FirstOrDefaultAsync(l => l.Id == request.ToLocationId && l.IsActive, ct);
        if (target is null) return NotFound(new { message = "Target storage location not found." });

        var fromId = piece.StorageLocationId;
        piece.StorageLocationId = target.Id;
        piece.BranchId = target.BranchId;
        piece.Status = target.Type == StorageLocationType.Vault ? PieceStatus.InVault : PieceStatus.InShowcase;
        piece.LastSeenAtUtc = DateTime.UtcNow;
        piece.LastSeenDeviceId = request.DeviceId ?? "API-TRANSFER";
        piece.UpdatedAtUtc = DateTime.UtcNow;

        _db.PieceCustodyLogs.Add(new PieceCustodyLog
        {
            PieceId = piece.Id,
            FromLocationId = fromId,
            ToLocationId = target.Id,
            Action = CustodyAction.VaultMove,
            PerformedByUserId = CurrentUserId(),
            DeviceId = request.DeviceId ?? "API-TRANSFER",
            Notes = request.Notes
        });

        await _db.SaveChangesAsync(ct);
        piece.StorageLocation = target;

        var rateMap = await LoadCurrentRatesAsync(piece.BranchId, ct);
        return Ok(MapDto(piece, rateMap));
    }

    [HttpPost("{id:guid}/retag")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin")]
    public async Task<ActionResult<JewelPieceDto>> ReTag(Guid id, [FromBody] ReTagPieceRequest request, CancellationToken ct)
    {
        var newEpc = request.NewRfidEpc.Trim().ToUpperInvariant();
        if (newEpc.Length < 8)
            return BadRequest(new { message = "New RFID EPC must be at least 8 characters." });

        var piece = await _db.JewelPieces
            .Include(p => p.Design).ThenInclude(d => d.Category)
            .Include(p => p.StorageLocation)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive, ct);

        if (piece is null) return NotFound(new { message = "Piece not found." });
        if (piece.Status == PieceStatus.Sold)
            return BadRequest(new { message = "Sold pieces cannot be re-tagged. Sold tags remain retired for audit integrity." });

        if (string.Equals(piece.RfidEpc, newEpc, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "New EPC is identical to the currently mapped EPC." });

        var conflict = await _db.JewelPieces.FirstOrDefaultAsync(p => p.RfidEpc.ToUpper() == newEpc && p.Id != id, ct);
        if (conflict is not null)
            return Conflict(new { message = $"RFID EPC '{newEpc}' is already mapped to tag '{conflict.TagCode}'." });

        var oldEpc = piece.RfidEpc;
        piece.RfidEpc = newEpc;
        piece.RfidTid = string.IsNullOrWhiteSpace(request.NewRfidTid) ? piece.RfidTid : request.NewRfidTid.Trim().ToUpperInvariant();
        piece.LastSeenAtUtc = DateTime.UtcNow;
        piece.LastSeenDeviceId = string.IsNullOrWhiteSpace(request.DeviceId) ? "WEB-RETAG" : request.DeviceId.Trim();
        piece.UpdatedAtUtc = DateTime.UtcNow;

        var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Replaced pre-encoded RFID tag" : request.Reason.Trim();
        _db.PieceCustodyLogs.Add(new PieceCustodyLog
        {
            PieceId = piece.Id,
            FromLocationId = piece.StorageLocationId,
            ToLocationId = piece.StorageLocationId,
            Action = CustodyAction.ReTag,
            PerformedByUserId = CurrentUserId(),
            DeviceId = piece.LastSeenDeviceId,
            Notes = $"Re-tag: {oldEpc} -> {newEpc} ({reason})"
        });

        await _db.SaveChangesAsync(ct);
        var rateMap = await LoadCurrentRatesAsync(piece.BranchId, ct);
        return Ok(MapDto(piece, rateMap));
    }

    [HttpGet("{id:guid}/custody")]
    public async Task<ActionResult<IReadOnlyList<CustodyLogDto>>> GetCustodyLogs(Guid id, CancellationToken ct)
    {
        var logs = await _db.PieceCustodyLogs
            .Include(c => c.FromLocation)
            .Include(c => c.ToLocation)
            .Where(c => c.PieceId == id)
            .OrderByDescending(c => c.OccurredAtUtc)
            .Select(c => new CustodyLogDto(
                c.Id,
                c.PieceId,
                c.FromLocation != null ? c.FromLocation.Code : null,
                c.ToLocation != null ? c.ToLocation.Code : null,
                c.Action,
                c.PerformedByUserId,
                c.DeviceId,
                c.Notes,
                c.OccurredAtUtc))
            .ToListAsync(ct);

        return Ok(logs);
    }

    private async Task<Dictionary<(Guid BranchId, MetalType Metal, string Purity), decimal>> LoadCurrentRatesAsync(
        Guid? branchId, CancellationToken ct)
    {
        var query = _db.MetalRates.Where(r => r.IsActive && r.IsCurrent);
        if (branchId.HasValue) query = query.Where(r => r.BranchId == branchId.Value);
        var list = await query.ToListAsync(ct);
        return list.ToDictionary(r => (r.BranchId, r.MetalType, r.Purity.ToUpperInvariant()), r => r.RatePerGram);
    }

    private JewelPieceDto MapDto(
        JewelPiece p,
        Dictionary<(Guid BranchId, MetalType Metal, string Purity), decimal> rateMap)
    {
        PriceBreakdownDto? price = null;
        if (rateMap.TryGetValue((p.BranchId, p.MetalType, p.Purity.ToUpperInvariant()), out var rate))
        {
            price = _pricing.CalculatePiecePrice(
                p.GrossWeightGrams, p.StoneWeightGrams, rate,
                p.MakingChargeType, p.MakingChargeValue, p.StoneValuation);
        }

        return new JewelPieceDto(
            p.Id, p.DesignId, p.Design.Name, p.Design.Category.Name, p.BranchId,
            p.StorageLocationId, p.StorageLocation.Code, p.StorageLocation.Name,
            p.TagCode, p.RfidEpc, p.RfidTid, p.HuidCode, p.MetalType, p.Purity,
            p.GrossWeightGrams, p.StoneWeightGrams, p.NetWeightGrams,
            p.MakingChargeType, p.MakingChargeValue, p.StoneValuation,
            p.CertNumber, p.Description, p.Status, p.LastSeenAtUtc, p.LastSeenDeviceId, price);
    }

    private Guid CurrentUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
}
