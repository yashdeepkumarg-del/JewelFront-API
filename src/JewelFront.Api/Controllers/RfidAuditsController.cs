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
[Route("api/v1/rfid")]
[Authorize]
public class RfidAuditsController : ControllerBase
{
    private readonly IJewelDbContext _db;
    private readonly IRfidAuditReconciler _reconciler;
    private readonly IRfidRealtimeNotifier _notifier;

    public RfidAuditsController(
        IJewelDbContext db,
        IRfidAuditReconciler reconciler,
        IRfidRealtimeNotifier notifier)
    {
        _db = db;
        _reconciler = reconciler;
        _notifier = notifier;
    }

    [HttpPost("sessions/reconcile")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin,VaultAuditOperator")]
    public async Task<ActionResult<RfidAuditSessionDetailDto>> SubmitAndReconcile(
        [FromBody] SubmitAuditSessionRequest request, CancellationToken ct)
    {
        var allBranchPieces = await _db.JewelPieces
            .Include(p => p.Design)
            .Where(p => p.IsActive && p.BranchId == request.BranchId)
            .ToListAsync(ct);

        var expectedPieces = allBranchPieces
            .Where(p => p.Status != PieceStatus.Sold &&
                        (!request.StorageLocationId.HasValue || p.StorageLocationId == request.StorageLocationId.Value))
            .ToList();

        var result = _reconciler.Reconcile(request.StorageLocationId, expectedPieces, allBranchPieces, request.Scans);
        var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;

        var session = new RfidAuditSession
        {
            BranchId = request.BranchId,
            StorageLocationId = request.StorageLocationId,
            DeviceId = string.IsNullOrWhiteSpace(request.DeviceId) ? "UNKNOWN-DEVICE" : request.DeviceId.Trim(),
            StartedByUserId = userId,
            StartedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = DateTime.UtcNow,
            Status = AuditStatus.Completed,
            TotalExpected = result.TotalExpected,
            TotalScanned = result.TotalScanned,
            TotalMatched = result.TotalMatched,
            TotalMissing = result.TotalMissing,
            TotalMisplaced = result.TotalMisplaced,
            TotalSoldWarnings = result.TotalSoldWarnings,
            Notes = request.Notes
        };

        var piecesById = allBranchPieces.ToDictionary(p => p.Id);

        foreach (var item in result.Items)
        {
            session.Logs.Add(new RfidAuditLog
            {
                PieceId = item.PieceId,
                RfidEpc = item.RfidEpc,
                MatchResult = item.MatchResult,
                Rssi = item.Rssi,
                ExpectedLocationId = item.ExpectedLocationId,
                ScannedLocationId = item.ScannedLocationId,
                ScannedAtUtc = item.ScannedAtUtc
            });

            if (item.PieceId.HasValue && item.MatchResult is AuditMatchResult.Matched or AuditMatchResult.Misplaced &&
                piecesById.TryGetValue(item.PieceId.Value, out var piece))
            {
                piece.LastSeenAtUtc = item.ScannedAtUtc;
                piece.LastSeenDeviceId = session.DeviceId;
                _db.PieceCustodyLogs.Add(new PieceCustodyLog
                {
                    PieceId = piece.Id,
                    FromLocationId = piece.StorageLocationId,
                    ToLocationId = request.StorageLocationId ?? piece.StorageLocationId,
                    Action = CustodyAction.AuditScan,
                    PerformedByUserId = userId,
                    DeviceId = session.DeviceId,
                    Notes = $"Audit match: {item.MatchResult}"
                });
            }
        }

        _db.RfidAuditSessions.Add(session);
        await _db.SaveChangesAsync(ct);

        var locationCode = request.StorageLocationId.HasValue
            ? await _db.StorageLocations.Where(l => l.Id == request.StorageLocationId.Value).Select(l => l.Code).FirstOrDefaultAsync(ct)
            : null;

        var summary = new RfidAuditSessionSummaryDto(
            session.Id, session.BranchId, session.StorageLocationId, locationCode, session.DeviceId,
            session.StartedByUserId, session.StartedAtUtc, session.CompletedAtUtc, session.Status,
            session.TotalExpected, session.TotalScanned, session.TotalMatched,
            session.TotalMissing, session.TotalMisplaced, session.TotalSoldWarnings, session.Notes);

        await _notifier.BroadcastAuditCompletedAsync(session.BranchId, summary, ct);

        var logDtos = session.Logs.Select(l =>
        {
            var p = l.PieceId.HasValue && piecesById.TryGetValue(l.PieceId.Value, out var found) ? found : null;
            return new RfidAuditLogDto(
                l.Id, l.PieceId, p?.TagCode, p?.Design.Name, l.RfidEpc, l.MatchResult,
                l.Rssi, l.ExpectedLocationId, l.ScannedLocationId, l.ScannedAtUtc,
                l.IsResolved, l.ResolutionNote);
        }).ToList();

        return Ok(new RfidAuditSessionDetailDto(summary, logDtos));
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<IReadOnlyList<RfidAuditSessionSummaryDto>>> GetSessions(
        [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = _db.RfidAuditSessions.Include(s => s.StorageLocation).AsQueryable();
        if (branchId.HasValue) query = query.Where(s => s.BranchId == branchId.Value);

        var list = await query
            .OrderByDescending(s => s.StartedAtUtc)
            .Take(50)
            .Select(s => new RfidAuditSessionSummaryDto(
                s.Id, s.BranchId, s.StorageLocationId,
                s.StorageLocation != null ? s.StorageLocation.Code : null,
                s.DeviceId, s.StartedByUserId, s.StartedAtUtc, s.CompletedAtUtc, s.Status,
                s.TotalExpected, s.TotalScanned, s.TotalMatched,
                s.TotalMissing, s.TotalMisplaced, s.TotalSoldWarnings, s.Notes))
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpGet("sessions/{id:guid}")]
    public async Task<ActionResult<RfidAuditSessionDetailDto>> GetSession(Guid id, CancellationToken ct)
    {
        var session = await _db.RfidAuditSessions
            .Include(s => s.StorageLocation)
            .Include(s => s.Logs).ThenInclude(l => l.Piece!).ThenInclude(p => p.Design)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

        if (session is null) return NotFound();

        var summary = new RfidAuditSessionSummaryDto(
            session.Id, session.BranchId, session.StorageLocationId, session.StorageLocation?.Code,
            session.DeviceId, session.StartedByUserId, session.StartedAtUtc, session.CompletedAtUtc, session.Status,
            session.TotalExpected, session.TotalScanned, session.TotalMatched,
            session.TotalMissing, session.TotalMisplaced, session.TotalSoldWarnings, session.Notes);

        var logs = session.Logs
            .OrderBy(l => l.MatchResult)
            .ThenBy(l => l.RfidEpc)
            .Select(l => new RfidAuditLogDto(
                l.Id, l.PieceId, l.Piece?.TagCode, l.Piece?.Design.Name, l.RfidEpc, l.MatchResult,
                l.Rssi, l.ExpectedLocationId, l.ScannedLocationId, l.ScannedAtUtc,
                l.IsResolved, l.ResolutionNote))
            .ToList();

        return Ok(new RfidAuditSessionDetailDto(summary, logs));
    }

    [HttpPost("sessions/{id:guid}/resolve-misplaced")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin")]
    public async Task<IActionResult> ResolveMisplaced(Guid id, [FromBody] ResolveMisplacedRequest request, CancellationToken ct)
    {
        var log = await _db.RfidAuditLogs
            .Include(l => l.Piece)
            .FirstOrDefaultAsync(l => l.Id == request.LogId && l.AuditSessionId == id, ct);

        if (log is null) return NotFound();

        log.IsResolved = true;
        log.ResolutionNote = request.Note ?? "Resolved from console";

        if (request.MoveToScannedLocation && log.Piece != null && log.ScannedLocationId.HasValue)
        {
            var oldLoc = log.Piece.StorageLocationId;
            log.Piece.StorageLocationId = log.ScannedLocationId.Value;
            log.Piece.UpdatedAtUtc = DateTime.UtcNow;
            var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
            _db.PieceCustodyLogs.Add(new PieceCustodyLog
            {
                PieceId = log.Piece.Id,
                FromLocationId = oldLoc,
                ToLocationId = log.ScannedLocationId.Value,
                Action = CustodyAction.VaultMove,
                PerformedByUserId = userId,
                DeviceId = "AUDIT-RESOLVE",
                Notes = log.ResolutionNote
            });
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new { resolved = true, logId = log.Id });
    }

    [HttpPost("estimates/push")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin,CounterCashier,VaultAuditOperator")]
    public async Task<IActionResult> PushEstimate([FromBody] PushEstimateRequest request, CancellationToken ct)
    {
        var payload = new
        {
            id = Guid.NewGuid(),
            branchId = request.BranchId,
            customerName = request.CustomerName,
            customerPhone = request.CustomerPhone,
            epcs = request.Epcs.Select(e => e.Trim().ToUpperInvariant()).Distinct().ToList(),
            notes = request.Notes,
            pushedAtUtc = DateTime.UtcNow
        };

        await _notifier.BroadcastEstimatePushedAsync(request.BranchId, payload, ct);
        return Ok(payload);
    }
}
