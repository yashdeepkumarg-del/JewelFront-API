using JewelFront.Domain.Enums;

namespace JewelFront.Application.DTOs;

public record LoginRequest(string Email, string Password);

public record AuthUserDto(
    Guid Id,
    Guid StoreId,
    string FullName,
    string Email,
    string Role,
    IReadOnlyCollection<Guid> BranchIds,
    IReadOnlyCollection<string> Permissions);

public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, AuthUserDto User);

public record StoreDto(Guid Id, string Code, string Name, string? GstNumber, string? Phone);

public record BranchDto(Guid Id, Guid StoreId, string Code, string Name, string? City, string? Phone);

public record StorageLocationDto(
    Guid Id,
    Guid BranchId,
    string Code,
    string Name,
    StorageLocationType Type,
    Guid? CustodianUserId,
    int PieceCount);

public record CreateStorageLocationRequest(
    Guid BranchId,
    string Code,
    string Name,
    StorageLocationType Type,
    Guid? CustodianUserId);

public record MetalRateDto(
    Guid Id,
    Guid BranchId,
    string BranchName,
    MetalType MetalType,
    string Purity,
    decimal RatePerGram,
    DateTime EffectiveFromUtc,
    bool IsCurrent);

public record UpsertMetalRateRequest(
    Guid BranchId,
    MetalType MetalType,
    string Purity,
    decimal RatePerGram);

public record CategoryDto(Guid Id, string Code, string Name);

public record JewelDesignDto(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string StyleCode,
    string Name,
    string HsnCode,
    MetalType MetalType,
    string DefaultPurity,
    string? ImageUrl);

public record CreateJewelDesignRequest(
    Guid CategoryId,
    string StyleCode,
    string Name,
    string HsnCode,
    MetalType MetalType,
    string DefaultPurity,
    string? ImageUrl);

public record PriceBreakdownDto(
    decimal GrossWeightGrams,
    decimal StoneWeightGrams,
    decimal NetWeightGrams,
    decimal RatePerGram,
    decimal MetalValue,
    decimal MakingCharge,
    decimal StoneValuation,
    decimal DiscountAmount,
    decimal TaxableAmount,
    decimal GstPercent,
    decimal GstAmount,
    decimal LineTotal);

public record JewelPieceDto(
    Guid Id,
    Guid DesignId,
    string DesignName,
    string CategoryName,
    Guid BranchId,
    Guid StorageLocationId,
    string LocationCode,
    string LocationName,
    string TagCode,
    string RfidEpc,
    string? RfidTid,
    string? HuidCode,
    MetalType MetalType,
    string Purity,
    decimal GrossWeightGrams,
    decimal StoneWeightGrams,
    decimal NetWeightGrams,
    MakingChargeType MakingChargeType,
    decimal MakingChargeValue,
    decimal StoneValuation,
    string? CertNumber,
    string? Description,
    PieceStatus Status,
    DateTime? LastSeenAtUtc,
    string? LastSeenDeviceId,
    PriceBreakdownDto? EstimatedPrice);

public record CreateJewelPieceRequest(
    Guid DesignId,
    Guid BranchId,
    Guid StorageLocationId,
    string TagCode,
    string RfidEpc,
    string? RfidTid,
    string? HuidCode,
    MetalType MetalType,
    string Purity,
    decimal GrossWeightGrams,
    decimal StoneWeightGrams,
    MakingChargeType MakingChargeType,
    decimal MakingChargeValue,
    decimal StoneValuation,
    string? CertNumber,
    string? Description,
    PieceStatus Status = PieceStatus.InVault);

public record UpdateJewelPieceRequest(
    string? HuidCode,
    decimal GrossWeightGrams,
    decimal StoneWeightGrams,
    MakingChargeType MakingChargeType,
    decimal MakingChargeValue,
    decimal StoneValuation,
    string? CertNumber,
    string? Description,
    PieceStatus Status);

public record TransferPieceRequest(
    Guid ToLocationId,
    string? DeviceId,
    string? Notes);

public record CheckEpcResponse(
    string RfidEpc,
    bool IsAvailable,
    Guid? PieceId,
    string? AssignedTagCode,
    string? AssignedDesignName,
    PieceStatus? Status,
    string? LocationCode);

public record ReTagPieceRequest(
    string NewRfidEpc,
    string? NewRfidTid,
    string? DeviceId,
    string? Reason);

public record BatchResolveEpcRequest(
    Guid BranchId,
    IReadOnlyCollection<string> Epcs);

public record BatchResolveEpcResponse(
    IReadOnlyCollection<JewelPieceDto> Matched,
    IReadOnlyCollection<string> UnknownEpcs);

public record CustodyLogDto(
    Guid Id,
    Guid PieceId,
    string? FromLocationCode,
    string? ToLocationCode,
    CustodyAction Action,
    Guid PerformedByUserId,
    string? DeviceId,
    string? Notes,
    DateTime OccurredAtUtc);

public record RfidTagReadInput(string RfidEpc, int? Rssi = null, DateTime? ScannedAtUtc = null);

public record SubmitAuditSessionRequest(
    Guid BranchId,
    Guid? StorageLocationId,
    string DeviceId,
    IReadOnlyCollection<RfidTagReadInput> Scans,
    string? Notes);

public record RfidAuditLogDto(
    Guid Id,
    Guid? PieceId,
    string? TagCode,
    string? DesignName,
    string RfidEpc,
    AuditMatchResult MatchResult,
    int? Rssi,
    Guid? ExpectedLocationId,
    Guid? ScannedLocationId,
    DateTime ScannedAtUtc,
    bool IsResolved,
    string? ResolutionNote);

public record RfidAuditSessionSummaryDto(
    Guid Id,
    Guid BranchId,
    Guid? StorageLocationId,
    string? LocationCode,
    string DeviceId,
    Guid StartedByUserId,
    DateTime StartedAtUtc,
    DateTime? CompletedAtUtc,
    AuditStatus Status,
    int TotalExpected,
    int TotalScanned,
    int TotalMatched,
    int TotalMissing,
    int TotalMisplaced,
    int TotalSoldWarnings,
    string? Notes);

public record RfidAuditSessionDetailDto(
    RfidAuditSessionSummaryDto Summary,
    IReadOnlyCollection<RfidAuditLogDto> Logs);

public record ResolveMisplacedRequest(Guid LogId, bool MoveToScannedLocation, string? Note);

public record PushEstimateRequest(
    Guid BranchId,
    string? CustomerName,
    string? CustomerPhone,
    IReadOnlyCollection<string> Epcs,
    string? Notes);

public record CalculatePricePreviewRequest(
    MetalType MetalType,
    decimal GrossWeightGrams,
    decimal StoneWeightGrams,
    decimal RatePerGram,
    MakingChargeType MakingChargeType,
    decimal MakingChargeValue,
    decimal StoneValuation,
    decimal DiscountAmount = 0m,
    decimal GstPercent = 3.00m);

public record CalculateOldGoldRequest(
    decimal GrossWeightGrams,
    decimal PurityPercent,
    decimal ExchangeRatePerGram);

public record OldGoldCalculationDto(
    decimal GrossWeightGrams,
    decimal PurityPercent,
    decimal NetFineWeightGrams,
    decimal ExchangeRatePerGram,
    decimal EvaluatedAmount);

public record CustomerDto(
    Guid Id,
    string FullName,
    string Phone,
    string? Email,
    string? PanNumber,
    string? Address);

public record CreateCustomerRequest(
    string FullName,
    string Phone,
    string? Email,
    string? PanNumber,
    string? Address);

public record InvoiceItemInput(
    Guid PieceId,
    decimal DiscountAmount = 0m,
    decimal GstPercent = 3.00m,
    string? ItemRemark = null);

public record OldGoldExchangeInput(
    MetalType MetalType,
    decimal GrossWeightGrams,
    decimal PurityPercent,
    decimal ExchangeRatePerGram,
    string? Notes = null);

public record InvoicePaymentInput(
    PaymentMethod Method,
    decimal Amount,
    string? ReferenceNumber = null);

public record CreateInvoiceRequest(
    Guid BranchId,
    Guid CustomerId,
    IReadOnlyCollection<InvoiceItemInput> Items,
    IReadOnlyCollection<OldGoldExchangeInput>? OldGoldExchanges,
    IReadOnlyCollection<InvoicePaymentInput> Payments,
    string? Remarks = null);

public record InvoiceItemDto(
    Guid Id,
    Guid PieceId,
    string TagCodeSnapshot,
    string RfidEpcSnapshot,
    decimal GrossWeightGrams,
    decimal StoneWeightGrams,
    decimal NetWeightGrams,
    decimal MetalRateAtSale,
    decimal MetalValue,
    decimal MakingCharged,
    decimal StoneValuation,
    decimal DiscountAmount,
    decimal GstPercent,
    decimal GstAmount,
    decimal LineTotal,
    string? ItemRemark);

public record InvoicePaymentDto(
    Guid Id,
    PaymentMethod Method,
    decimal Amount,
    string? ReferenceNumber);

public record OldGoldExchangeDto(
    Guid Id,
    MetalType MetalType,
    decimal GrossWeightGrams,
    decimal PurityPercent,
    decimal NetWeightGrams,
    decimal ExchangeRatePerGram,
    decimal EvaluatedAmount,
    string? Notes);

public record InvoiceSummaryDto(
    Guid Id,
    Guid BranchId,
    Guid CustomerId,
    string CustomerName,
    string InvoiceNumber,
    DateTime InvoiceDateUtc,
    InvoiceStatus Status,
    int ItemCount,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal GstAmount,
    decimal GrossTotalAmount,
    decimal OldGoldCreditAmount,
    decimal NetPayableAmount);

public record InvoiceDetailDto(
    InvoiceSummaryDto Summary,
    string? Remarks,
    IReadOnlyCollection<InvoiceItemDto> Items,
    IReadOnlyCollection<OldGoldExchangeDto> OldGoldExchanges,
    IReadOnlyCollection<InvoicePaymentDto> Payments);

public record SupplierDto(
    Guid Id,
    string Name,
    string? ContactPerson,
    string? Phone,
    string? GstNumber,
    bool IsKarigar);

public record CustomRepairJobDto(
    Guid Id,
    Guid BranchId,
    Guid CustomerId,
    string CustomerName,
    string CustomerPhone,
    Guid? KarigarSupplierId,
    string? KarigarName,
    string JobNumber,
    JobType JobType,
    string Description,
    decimal EstimatedWeightGrams,
    string Purity,
    decimal AdvancePaid,
    JobStatus Status,
    DateTime? DueDateUtc,
    DateTime CreatedAtUtc);

public record CreateCustomRepairJobRequest(
    Guid BranchId,
    Guid CustomerId,
    Guid? KarigarSupplierId,
    JobType JobType,
    string Description,
    decimal EstimatedWeightGrams,
    string Purity,
    decimal AdvancePaid,
    DateTime? DueDateUtc);

public record UpdateJobStatusRequest(
    JobStatus Status,
    Guid? KarigarSupplierId);
