using JewelFront.Domain.Common;
using JewelFront.Domain.Enums;

namespace JewelFront.Domain.Entities;

public class MetalRate : BaseEntity
{
    public Guid StoreId { get; set; }
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public MetalType MetalType { get; set; }
    public string Purity { get; set; } = string.Empty; // 24K, 22K, 18K, 14K, 999, 925, 950
    public decimal RatePerGram { get; set; }
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
    public bool IsCurrent { get; set; } = true;
}

public class StorageLocation : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public string Code { get; set; } = string.Empty; // e.g., VLT-01, CTR-01, TRY-G01
    public string Name { get; set; } = string.Empty;
    public StorageLocationType Type { get; set; }
    public Guid? CustodianUserId { get; set; }
    public ICollection<JewelPiece> Pieces { get; set; } = new List<JewelPiece>();
}

public class Category : BaseEntity
{
    public Guid StoreId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public ICollection<JewelDesign> Designs { get; set; } = new List<JewelDesign>();
}

public class JewelDesign : BaseEntity
{
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string StyleCode { get; set; } = string.Empty;
    public string HsnCode { get; set; } = "7113";
    public MetalType MetalType { get; set; } = MetalType.Gold;
    public string DefaultPurity { get; set; } = "22K";
    public string? ImageUrl { get; set; }
    public ICollection<JewelPiece> Pieces { get; set; } = new List<JewelPiece>();
}

public class JewelPiece : BaseEntity
{
    public Guid DesignId { get; set; }
    public JewelDesign Design { get; set; } = null!;
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public Guid StorageLocationId { get; set; }
    public StorageLocation StorageLocation { get; set; } = null!;

    public string TagCode { get; set; } = string.Empty;
    public string RfidEpc { get; set; } = string.Empty; // Unique 96/128-bit hex EPC
    public string? RfidTid { get; set; }
    public string? HuidCode { get; set; } // 6-char BIS HUID

    public MetalType MetalType { get; set; } = MetalType.Gold;
    public string Purity { get; set; } = "22K";
    public decimal GrossWeightGrams { get; set; }
    public decimal StoneWeightGrams { get; set; }
    public decimal NetWeightGrams { get; set; }

    public MakingChargeType MakingChargeType { get; set; } = MakingChargeType.Percent;
    public decimal MakingChargeValue { get; set; }
    public decimal StoneValuation { get; set; }
    public string? CertNumber { get; set; }
    public string? Description { get; set; }

    public PieceStatus Status { get; set; } = PieceStatus.InVault;
    public DateTime? LastSeenAtUtc { get; set; }
    public string? LastSeenDeviceId { get; set; }

    public ICollection<PieceCustodyLog> CustodyLogs { get; set; } = new List<PieceCustodyLog>();
}
