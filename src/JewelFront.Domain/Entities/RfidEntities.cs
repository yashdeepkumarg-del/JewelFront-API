using JewelFront.Domain.Common;
using JewelFront.Domain.Enums;

namespace JewelFront.Domain.Entities;

public class RfidAuditSession : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public Guid? StorageLocationId { get; set; }
    public StorageLocation? StorageLocation { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public Guid StartedByUserId { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public AuditStatus Status { get; set; } = AuditStatus.Completed;

    public int TotalExpected { get; set; }
    public int TotalScanned { get; set; }
    public int TotalMatched { get; set; }
    public int TotalMissing { get; set; }
    public int TotalMisplaced { get; set; }
    public int TotalSoldWarnings { get; set; }
    public string? Notes { get; set; }

    public ICollection<RfidAuditLog> Logs { get; set; } = new List<RfidAuditLog>();
}

public class RfidAuditLog : BaseEntity
{
    public Guid AuditSessionId { get; set; }
    public RfidAuditSession AuditSession { get; set; } = null!;
    public Guid? PieceId { get; set; }
    public JewelPiece? Piece { get; set; }
    public string RfidEpc { get; set; } = string.Empty;
    public AuditMatchResult MatchResult { get; set; }
    public int? Rssi { get; set; }
    public Guid? ExpectedLocationId { get; set; }
    public Guid? ScannedLocationId { get; set; }
    public DateTime ScannedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsResolved { get; set; }
    public string? ResolutionNote { get; set; }
}

public class PieceCustodyLog : BaseEntity
{
    public Guid PieceId { get; set; }
    public JewelPiece Piece { get; set; } = null!;
    public Guid? FromLocationId { get; set; }
    public StorageLocation? FromLocation { get; set; }
    public Guid? ToLocationId { get; set; }
    public StorageLocation? ToLocation { get; set; }
    public CustodyAction Action { get; set; }
    public Guid PerformedByUserId { get; set; }
    public string? DeviceId { get; set; }
    public string? Notes { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
