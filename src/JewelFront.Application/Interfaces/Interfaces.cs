using JewelFront.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Application.Interfaces;

public interface IJewelDbContext
{
    DbSet<Store> Stores { get; }
    DbSet<Branch> Branches { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<User> Users { get; }
    DbSet<UserBranch> UserBranches { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<Expense> Expenses { get; }
    DbSet<Attendance> Attendances { get; }

    DbSet<MetalRate> MetalRates { get; }
    DbSet<StorageLocation> StorageLocations { get; }
    DbSet<Category> Categories { get; }
    DbSet<JewelDesign> JewelDesigns { get; }
    DbSet<JewelPiece> JewelPieces { get; }

    DbSet<JewelInvoice> JewelInvoices { get; }
    DbSet<JewelInvoiceItem> JewelInvoiceItems { get; }
    DbSet<InvoicePayment> InvoicePayments { get; }
    DbSet<OldGoldExchange> OldGoldExchanges { get; }
    DbSet<CustomRepairJob> CustomRepairJobs { get; }

    DbSet<RfidAuditSession> RfidAuditSessions { get; }
    DbSet<RfidAuditLog> RfidAuditLogs { get; }
    DbSet<PieceCustodyLog> PieceCustodyLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string storedHash);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(
        User user,
        string roleName,
        IReadOnlyCollection<Guid> branchIds,
        IReadOnlyCollection<string> permissions);
}

public interface IRfidRealtimeNotifier
{
    Task BroadcastTagScannedAsync(Guid branchId, object payload, CancellationToken cancellationToken = default);
    Task BroadcastAuditCompletedAsync(Guid branchId, object payload, CancellationToken cancellationToken = default);
    Task BroadcastEstimatePushedAsync(Guid branchId, object payload, CancellationToken cancellationToken = default);
}
