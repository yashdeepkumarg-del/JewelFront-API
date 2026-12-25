using JewelFront.Domain.Common;
using JewelFront.Domain.Enums;

namespace JewelFront.Domain.Entities;

public class JewelInvoice : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDateUtc { get; set; } = DateTime.UtcNow;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Completed;

    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GstAmount { get; set; }
    public decimal GrossTotalAmount { get; set; }
    public decimal OldGoldCreditAmount { get; set; }
    public decimal NetPayableAmount { get; set; }
    public string? Remarks { get; set; }
    public Guid CashierUserId { get; set; }

    public ICollection<JewelInvoiceItem> Items { get; set; } = new List<JewelInvoiceItem>();
    public ICollection<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
    public ICollection<OldGoldExchange> OldGoldExchanges { get; set; } = new List<OldGoldExchange>();
}

public class JewelInvoiceItem : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public JewelInvoice Invoice { get; set; } = null!;
    public Guid PieceId { get; set; }
    public JewelPiece Piece { get; set; } = null!;

    public string TagCodeSnapshot { get; set; } = string.Empty;
    public string RfidEpcSnapshot { get; set; } = string.Empty;
    public decimal GrossWeightGrams { get; set; }
    public decimal StoneWeightGrams { get; set; }
    public decimal NetWeightGrams { get; set; }
    public decimal MetalRateAtSale { get; set; }
    public decimal MetalValue { get; set; }
    public decimal MakingCharged { get; set; }
    public decimal StoneValuation { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GstPercent { get; set; } = 3.00m;
    public decimal GstAmount { get; set; }
    public decimal LineTotal { get; set; }
    public string? ItemRemark { get; set; }
}

public class InvoicePayment : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public JewelInvoice Invoice { get; set; } = null!;
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
}

public class OldGoldExchange : BaseEntity
{
    public Guid? InvoiceId { get; set; }
    public JewelInvoice? Invoice { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public MetalType MetalType { get; set; } = MetalType.Gold;
    public decimal GrossWeightGrams { get; set; }
    public decimal PurityPercent { get; set; }
    public decimal NetWeightGrams { get; set; }
    public decimal ExchangeRatePerGram { get; set; }
    public decimal EvaluatedAmount { get; set; }
    public string? Notes { get; set; }
}

public class CustomRepairJob : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public Guid? KarigarSupplierId { get; set; }
    public Supplier? Karigar { get; set; }
    public string JobNumber { get; set; } = string.Empty;
    public JobType JobType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal EstimatedWeightGrams { get; set; }
    public string Purity { get; set; } = "22K";
    public decimal AdvancePaid { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Received;
    public DateTime? DueDateUtc { get; set; }
}
