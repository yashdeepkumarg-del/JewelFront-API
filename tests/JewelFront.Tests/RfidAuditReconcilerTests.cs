using JewelFront.Application.DTOs;
using JewelFront.Application.Services;
using JewelFront.Domain.Entities;
using JewelFront.Domain.Enums;
using Xunit;

namespace JewelFront.Tests;

public class RfidAuditReconcilerTests
{
    private readonly RfidAuditReconciler _sut = new();

    [Fact]
    public void Reconcile_ClassifiesMatchedMissingMisplacedSoldAndUnknown()
    {
        var trayA = Guid.NewGuid();
        var trayB = Guid.NewGuid();

        var pMatched = new JewelPiece { Id = Guid.NewGuid(), RfidEpc = "EPC-001", StorageLocationId = trayA, Status = PieceStatus.InShowcase };
        var pMissing = new JewelPiece { Id = Guid.NewGuid(), RfidEpc = "EPC-002", StorageLocationId = trayA, Status = PieceStatus.InShowcase };
        var pMisplaced = new JewelPiece { Id = Guid.NewGuid(), RfidEpc = "EPC-003", StorageLocationId = trayB, Status = PieceStatus.InShowcase };
        var pSold = new JewelPiece { Id = Guid.NewGuid(), RfidEpc = "EPC-004", StorageLocationId = trayA, Status = PieceStatus.Sold };

        var expected = new[] { pMatched, pMissing };
        var allKnown = new[] { pMatched, pMissing, pMisplaced, pSold };

        var scans = new[]
        {
            new RfidTagReadInput("epc-001", Rssi: -55),
            new RfidTagReadInput("EPC-001", Rssi: -42), // duplicate should dedupe to stronger RSSI
            new RfidTagReadInput("EPC-003", Rssi: -60),
            new RfidTagReadInput("EPC-004", Rssi: -50),
            new RfidTagReadInput("EPC-999", Rssi: -70)
        };

        var result = _sut.Reconcile(trayA, expected, allKnown, scans);

        Assert.Equal(2, result.TotalExpected);
        Assert.Equal(4, result.TotalScanned);
        Assert.Equal(1, result.TotalMatched);
        Assert.Equal(1, result.TotalMissing);
        Assert.Equal(1, result.TotalMisplaced);
        Assert.Equal(1, result.TotalSoldWarnings);

        var matchedItem = Assert.Single(result.Items, i => i.RfidEpc == "EPC-001");
        Assert.Equal(AuditMatchResult.Matched, matchedItem.MatchResult);
        Assert.Equal(-42, matchedItem.Rssi);
        Assert.Contains(result.Items, i => i.RfidEpc == "EPC-002" && i.MatchResult == AuditMatchResult.Missing);
        Assert.Contains(result.Items, i => i.RfidEpc == "EPC-003" && i.MatchResult == AuditMatchResult.Misplaced);
        Assert.Contains(result.Items, i => i.RfidEpc == "EPC-004" && i.MatchResult == AuditMatchResult.SoldTagWarning);
        Assert.Contains(result.Items, i => i.RfidEpc == "EPC-999" && i.MatchResult == AuditMatchResult.UnknownTag);
    }
}
