namespace JewelFront.Domain.Enums;

public enum MetalType
{
    Gold = 1,
    Silver = 2,
    Platinum = 3
}

public enum StorageLocationType
{
    Vault = 1,
    Counter = 2,
    Tray = 3
}

public enum MakingChargeType
{
    Percent = 1,
    PerGram = 2,
    Flat = 3
}

public enum PieceStatus
{
    InVault = 1,
    InShowcase = 2,
    OnApproval = 3,
    InRepair = 4,
    Sold = 5,
    Transferred = 6,
    Missing = 7
}

public enum CustodyAction
{
    TagIn = 1,
    VaultMove = 2,
    AuditScan = 3,
    PosHold = 4,
    Sold = 5,
    Returned = 6,
    SentForRepair = 7,
    MarkedMissing = 8,
    ReTag = 9
}

public enum AuditStatus
{
    InProgress = 1,
    Completed = 2,
    Reconciled = 3
}

public enum AuditMatchResult
{
    Matched = 1,
    Missing = 2,
    Misplaced = 3,
    SoldTagWarning = 4,
    UnknownTag = 5
}

public enum InvoiceStatus
{
    Draft = 1,
    Completed = 2,
    Cancelled = 3,
    OnApproval = 4
}

public enum PaymentMethod
{
    Cash = 1,
    Upi = 2,
    Card = 3,
    BankTransfer = 4,
    AdvanceReceipt = 5,
    OldGoldCredit = 6
}

public enum JobType
{
    CustomOrder = 1,
    Repair = 2,
    Resizing = 3,
    Polishing = 4
}

public enum JobStatus
{
    Received = 1,
    AssignedToKarigar = 2,
    InProgress = 3,
    Ready = 4,
    Delivered = 5,
    Cancelled = 6
}
