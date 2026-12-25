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
[Route("api/v1/invoices")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly IJewelDbContext _db;
    private readonly IJewelPricingCalculator _pricing;

    public InvoicesController(IJewelDbContext db, IJewelPricingCalculator pricing)
    {
        _db = db;
        _pricing = pricing;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InvoiceSummaryDto>>> GetInvoices(
        [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = _db.JewelInvoices
            .Include(i => i.Customer)
            .Include(i => i.Items)
            .AsQueryable();

        if (branchId.HasValue)
            query = query.Where(i => i.BranchId == branchId.Value);

        var list = await query
            .OrderByDescending(i => i.InvoiceDateUtc)
            .Take(50)
            .Select(i => new InvoiceSummaryDto(
                i.Id, i.BranchId, i.CustomerId, i.Customer.FullName,
                i.InvoiceNumber, i.InvoiceDateUtc, i.Status, i.Items.Count,
                i.SubtotalAmount, i.DiscountAmount, i.GstAmount,
                i.GrossTotalAmount, i.OldGoldCreditAmount, i.NetPayableAmount))
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var inv = await _db.JewelInvoices
            .Include(i => i.Customer)
            .Include(i => i.Items)
            .Include(i => i.OldGoldExchanges)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

        if (inv is null) return NotFound();
        return Ok(MapDetail(inv));
    }

    [HttpPost]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin,CounterCashier")]
    public async Task<ActionResult<InvoiceDetailDto>> CreateInvoice(
        [FromBody] CreateInvoiceRequest request, CancellationToken ct)
    {
        if (request.Items.Count == 0)
            return BadRequest(new { message = "At least one serialized piece is required." });

        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId && b.IsActive, ct);
        if (branch is null) return NotFound(new { message = "Showroom not found." });

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.IsActive, ct);
        if (customer is null) return NotFound(new { message = "Customer not found." });

        var pieceIds = request.Items.Select(x => x.PieceId).Distinct().ToList();
        if (pieceIds.Count != request.Items.Count)
            return BadRequest(new { message = "Duplicate piece IDs in invoice items." });

        var pieces = await _db.JewelPieces
            .Include(p => p.StorageLocation)
            .Where(p => p.IsActive && pieceIds.Contains(p.Id))
            .ToListAsync(ct);

        if (pieces.Count != pieceIds.Count)
            return NotFound(new { message = "One or more pieces were not found." });

        var alreadySold = pieces.FirstOrDefault(p => p.Status == PieceStatus.Sold);
        if (alreadySold is not null)
            return Conflict(new { message = $"Piece '{alreadySold.TagCode}' ({alreadySold.RfidEpc}) is already sold." });

        var wrongBranch = pieces.FirstOrDefault(p => p.BranchId != request.BranchId);
        if (wrongBranch is not null)
            return BadRequest(new { message = $"Piece '{wrongBranch.TagCode}' does not belong to the selected showroom." });

        var activeRates = await _db.MetalRates
            .Where(r => r.BranchId == request.BranchId && r.IsActive && r.IsCurrent)
            .ToDictionaryAsync(r => (r.MetalType, r.Purity.ToUpperInvariant()), r => r.RatePerGram, ct);

        var piecesById = pieces.ToDictionary(p => p.Id);
        var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        var invoiceNumber = $"JF-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        var invoice = new JewelInvoice
        {
            BranchId = branch.Id,
            CustomerId = customer.Id,
            Customer = customer,
            InvoiceNumber = invoiceNumber,
            InvoiceDateUtc = DateTime.UtcNow,
            Status = InvoiceStatus.Completed,
            Remarks = request.Remarks?.Trim(),
            CashierUserId = userId
        };

        decimal subtotal = 0m;
        decimal discountTotal = 0m;
        decimal gstTotal = 0m;
        decimal grossTotal = 0m;

        foreach (var input in request.Items)
        {
            var piece = piecesById[input.PieceId];
            if (!activeRates.TryGetValue((piece.MetalType, piece.Purity.ToUpperInvariant()), out var rate))
                return BadRequest(new { message = $"No active metal rate configured for {piece.MetalType} {piece.Purity}." });

            var breakdown = _pricing.CalculatePiecePrice(
                piece.GrossWeightGrams,
                piece.StoneWeightGrams,
                rate,
                piece.MakingChargeType,
                piece.MakingChargeValue,
                piece.StoneValuation,
                input.DiscountAmount,
                input.GstPercent);

            subtotal += breakdown.TaxableAmount;
            discountTotal += breakdown.DiscountAmount;
            gstTotal += breakdown.GstAmount;
            grossTotal += breakdown.LineTotal;

            invoice.Items.Add(new JewelInvoiceItem
            {
                PieceId = piece.Id,
                TagCodeSnapshot = piece.TagCode,
                RfidEpcSnapshot = piece.RfidEpc,
                GrossWeightGrams = breakdown.GrossWeightGrams,
                StoneWeightGrams = breakdown.StoneWeightGrams,
                NetWeightGrams = breakdown.NetWeightGrams,
                MetalRateAtSale = breakdown.RatePerGram,
                MetalValue = breakdown.MetalValue,
                MakingCharged = breakdown.MakingCharge,
                StoneValuation = breakdown.StoneValuation,
                DiscountAmount = breakdown.DiscountAmount,
                GstPercent = breakdown.GstPercent,
                GstAmount = breakdown.GstAmount,
                LineTotal = breakdown.LineTotal,
                ItemRemark = input.ItemRemark?.Trim()
            });

            piece.Status = PieceStatus.Sold;
            piece.LastSeenAtUtc = DateTime.UtcNow;
            piece.LastSeenDeviceId = "POS-COUNTER";
            piece.UpdatedAtUtc = DateTime.UtcNow;

            _db.PieceCustodyLogs.Add(new PieceCustodyLog
            {
                PieceId = piece.Id,
                FromLocationId = piece.StorageLocationId,
                ToLocationId = null,
                Action = CustodyAction.Sold,
                PerformedByUserId = userId,
                DeviceId = "POS-COUNTER",
                Notes = $"Sold on invoice {invoiceNumber}"
            });
        }

        decimal oldGoldTotal = 0m;
        if (request.OldGoldExchanges is not null)
        {
            foreach (var og in request.OldGoldExchanges.Where(x => x.GrossWeightGrams > 0))
            {
                var calc = _pricing.CalculateOldGold(og.GrossWeightGrams, og.PurityPercent, og.ExchangeRatePerGram);
                oldGoldTotal += calc.EvaluatedAmount;
                invoice.OldGoldExchanges.Add(new OldGoldExchange
                {
                    CustomerId = customer.Id,
                    MetalType = og.MetalType,
                    GrossWeightGrams = calc.GrossWeightGrams,
                    PurityPercent = calc.PurityPercent,
                    NetWeightGrams = calc.NetFineWeightGrams,
                    ExchangeRatePerGram = calc.ExchangeRatePerGram,
                    EvaluatedAmount = calc.EvaluatedAmount,
                    Notes = og.Notes?.Trim()
                });
            }
        }

        var netPayable = Math.Max(0m, Math.Round(grossTotal - oldGoldTotal, 2, MidpointRounding.AwayFromZero));

        // External tenders (Cash/UPI/Card/BankTransfer/AdvanceReceipt) settle NetPayableAmount.
        var externalPayments = request.Payments
            .Where(p => p.Method != PaymentMethod.OldGoldCredit && p.Amount > 0)
            .ToList();
        var tenderSum = Math.Round(externalPayments.Sum(p => p.Amount), 2, MidpointRounding.AwayFromZero);

        if (Math.Abs(tenderSum - netPayable) > 1.00m)
        {
            return BadRequest(new
            {
                message = $"Split tender total ({tenderSum:F2}) must match net payable ({netPayable:F2}) within ₹1.00 rounding."
            });
        }

        foreach (var pay in externalPayments)
        {
            invoice.Payments.Add(new InvoicePayment
            {
                Method = pay.Method,
                Amount = Math.Round(pay.Amount, 2, MidpointRounding.AwayFromZero),
                ReferenceNumber = pay.ReferenceNumber?.Trim()
            });
        }

        if (oldGoldTotal > 0m)
        {
            invoice.Payments.Add(new InvoicePayment
            {
                Method = PaymentMethod.OldGoldCredit,
                Amount = Math.Round(oldGoldTotal, 2, MidpointRounding.AwayFromZero),
                ReferenceNumber = "OLD-GOLD-EXCH"
            });
        }

        invoice.SubtotalAmount = Math.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        invoice.DiscountAmount = Math.Round(discountTotal, 2, MidpointRounding.AwayFromZero);
        invoice.GstAmount = Math.Round(gstTotal, 2, MidpointRounding.AwayFromZero);
        invoice.GrossTotalAmount = Math.Round(grossTotal, 2, MidpointRounding.AwayFromZero);
        invoice.OldGoldCreditAmount = Math.Round(oldGoldTotal, 2, MidpointRounding.AwayFromZero);
        invoice.NetPayableAmount = netPayable;

        _db.JewelInvoices.Add(invoice);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = invoice.Id }, MapDetail(invoice));
    }

    private static InvoiceDetailDto MapDetail(JewelInvoice inv) => new(
        Summary: new InvoiceSummaryDto(
            inv.Id, inv.BranchId, inv.CustomerId, inv.Customer.FullName,
            inv.InvoiceNumber, inv.InvoiceDateUtc, inv.Status, inv.Items.Count,
            inv.SubtotalAmount, inv.DiscountAmount, inv.GstAmount,
            inv.GrossTotalAmount, inv.OldGoldCreditAmount, inv.NetPayableAmount),
        Remarks: inv.Remarks,
        Items: inv.Items.Select(i => new InvoiceItemDto(
            i.Id, i.PieceId, i.TagCodeSnapshot, i.RfidEpcSnapshot,
            i.GrossWeightGrams, i.StoneWeightGrams, i.NetWeightGrams,
            i.MetalRateAtSale, i.MetalValue, i.MakingCharged, i.StoneValuation,
            i.DiscountAmount, i.GstPercent, i.GstAmount, i.LineTotal, i.ItemRemark)).ToList(),
        OldGoldExchanges: inv.OldGoldExchanges.Select(o => new OldGoldExchangeDto(
            o.Id, o.MetalType, o.GrossWeightGrams, o.PurityPercent,
            o.NetWeightGrams, o.ExchangeRatePerGram, o.EvaluatedAmount, o.Notes)).ToList(),
        Payments: inv.Payments.Select(p => new InvoicePaymentDto(
            p.Id, p.Method, p.Amount, p.ReferenceNumber)).ToList());
}
