using JewelFront.Application.DTOs;
using JewelFront.Domain.Entities;
using JewelFront.Domain.Enums;

namespace JewelFront.Application.Services;

public record AuditReconciliationItem(
    Guid? PieceId,
    string RfidEpc,
    AuditMatchResult MatchResult,
    int? Rssi,
    Guid? ExpectedLocationId,
    Guid? ScannedLocationId,
    DateTime ScannedAtUtc);

public record AuditReconciliationResult(
    int TotalExpected,
    int TotalScanned,
    int TotalMatched,
    int TotalMissing,
    int TotalMisplaced,
    int TotalSoldWarnings,
    IReadOnlyList<AuditReconciliationItem> Items);

public interface IRfidAuditReconciler
{
    AuditReconciliationResult Reconcile(
        Guid? targetLocationId,
        IReadOnlyCollection<JewelPiece> expectedPieces,
        IReadOnlyCollection<JewelPiece> allKnownBranchPieces,
        IReadOnlyCollection<RfidTagReadInput> scans);
}

public sealed class RfidAuditReconciler : IRfidAuditReconciler
{
    public AuditReconciliationResult Reconcile(
        Guid? targetLocationId,
        IReadOnlyCollection<JewelPiece> expectedPieces,
        IReadOnlyCollection<JewelPiece> allKnownBranchPieces,
        IReadOnlyCollection<RfidTagReadInput> scans)
    {
        var dedupedScans = scans
            .Where(s => !string.IsNullOrWhiteSpace(s.RfidEpc))
            .GroupBy(s => s.RfidEpc.Trim().ToUpperInvariant())
            .Select(g => g
                .OrderByDescending(x => x.Rssi ?? int.MinValue)
                .ThenByDescending(x => x.ScannedAtUtc ?? DateTime.MinValue)
                .First())
            .ToList();

        var expectedByEpc = expectedPieces
            .ToDictionary(p => p.RfidEpc.Trim().ToUpperInvariant(), p => p);

        var knownByEpc = allKnownBranchPieces
            .ToDictionary(p => p.RfidEpc.Trim().ToUpperInvariant(), p => p);

        var items = new List<AuditReconciliationItem>();
        var scannedEpcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var matched = 0;
        var misplaced = 0;
        var soldWarnings = 0;

        foreach (var scan in dedupedScans)
        {
            var epc = scan.RfidEpc.Trim().ToUpperInvariant();
            scannedEpcs.Add(epc);
            var scannedAt = scan.ScannedAtUtc ?? DateTime.UtcNow;

            if (knownByEpc.TryGetValue(epc, out var piece))
            {
                if (piece.Status == PieceStatus.Sold)
                {
                    soldWarnings++;
                    items.Add(new AuditReconciliationItem(
                        piece.Id, epc, AuditMatchResult.SoldTagWarning, scan.Rssi,
                        piece.StorageLocationId, targetLocationId, scannedAt));
                }
                else if (expectedByEpc.ContainsKey(epc))
                {
                    matched++;
                    items.Add(new AuditReconciliationItem(
                        piece.Id, epc, AuditMatchResult.Matched, scan.Rssi,
                        piece.StorageLocationId, targetLocationId ?? piece.StorageLocationId, scannedAt));
                }
                else
                {
                    misplaced++;
                    items.Add(new AuditReconciliationItem(
                        piece.Id, epc, AuditMatchResult.Misplaced, scan.Rssi,
                        piece.StorageLocationId, targetLocationId, scannedAt));
                }
            }
            else
            {
                items.Add(new AuditReconciliationItem(
                    null, epc, AuditMatchResult.UnknownTag, scan.Rssi,
                    null, targetLocationId, scannedAt));
            }
        }

        var missing = 0;
        foreach (var expected in expectedPieces)
        {
            var epc = expected.RfidEpc.Trim().ToUpperInvariant();
            if (!scannedEpcs.Contains(epc))
            {
                missing++;
                items.Add(new AuditReconciliationItem(
                    expected.Id, epc, AuditMatchResult.Missing, null,
                    expected.StorageLocationId, targetLocationId, DateTime.UtcNow));
            }
        }

        return new AuditReconciliationResult(
            TotalExpected: expectedPieces.Count,
            TotalScanned: dedupedScans.Count,
            TotalMatched: matched,
            TotalMissing: missing,
            TotalMisplaced: misplaced,
            TotalSoldWarnings: soldWarnings,
            Items: items);
    }
}
