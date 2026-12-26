using JewelFront.Application.Interfaces;
using JewelFront.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Infrastructure.Persistence;

public class JewelDbContext : DbContext, IJewelDbContext
{
    public JewelDbContext(DbContextOptions<JewelDbContext> options) : base(options)
    {
    }

    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Attendance> Attendances => Set<Attendance>();

    public DbSet<MetalRate> MetalRates => Set<MetalRate>();
    public DbSet<StorageLocation> StorageLocations => Set<StorageLocation>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<JewelDesign> JewelDesigns => Set<JewelDesign>();
    public DbSet<JewelPiece> JewelPieces => Set<JewelPiece>();

    public DbSet<JewelInvoice> JewelInvoices => Set<JewelInvoice>();
    public DbSet<JewelInvoiceItem> JewelInvoiceItems => Set<JewelInvoiceItem>();
    public DbSet<InvoicePayment> InvoicePayments => Set<InvoicePayment>();
    public DbSet<OldGoldExchange> OldGoldExchanges => Set<OldGoldExchange>();
    public DbSet<CustomRepairJob> CustomRepairJobs => Set<CustomRepairJob>();

    public DbSet<RfidAuditSession> RfidAuditSessions => Set<RfidAuditSession>();
    public DbSet<RfidAuditLog> RfidAuditLogs => Set<RfidAuditLog>();
    public DbSet<PieceCustodyLog> PieceCustodyLogs => Set<PieceCustodyLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Composite Keys
        modelBuilder.Entity<RolePermission>().HasKey(rp => new { rp.RoleId, rp.PermissionId });
        modelBuilder.Entity<UserBranch>().HasKey(ub => new { ub.UserId, ub.BranchId });

        // Unique Indexes
        modelBuilder.Entity<Store>().HasIndex(s => s.Code).IsUnique();
        modelBuilder.Entity<Branch>().HasIndex(b => new { b.StoreId, b.Code }).IsUnique();
        modelBuilder.Entity<Role>().HasIndex(r => r.Name).IsUnique();
        modelBuilder.Entity<Permission>().HasIndex(p => p.Code).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<StorageLocation>().HasIndex(l => new { l.BranchId, l.Code }).IsUnique();
        modelBuilder.Entity<Category>().HasIndex(c => new { c.StoreId, c.Code }).IsUnique();
        modelBuilder.Entity<JewelDesign>().HasIndex(d => d.StyleCode).IsUnique();

        modelBuilder.Entity<JewelPiece>(entity =>
        {
            entity.HasIndex(p => p.RfidEpc).IsUnique();
            entity.HasIndex(p => p.TagCode).IsUnique();
            var huidFilter = Database.IsNpgsql() ? "\"HuidCode\" IS NOT NULL" : "[HuidCode] IS NOT NULL";
            entity.HasIndex(p => p.HuidCode).IsUnique().HasFilter(huidFilter);
            entity.Property(p => p.RfidEpc).HasMaxLength(64).IsRequired();
            entity.Property(p => p.TagCode).HasMaxLength(40).IsRequired();
            entity.Property(p => p.HuidCode).HasMaxLength(16);
            entity.Property(p => p.Purity).HasMaxLength(16).IsRequired();
            entity.Property(p => p.GrossWeightGrams).HasPrecision(10, 3);
            entity.Property(p => p.StoneWeightGrams).HasPrecision(10, 3);
            entity.Property(p => p.NetWeightGrams).HasPrecision(10, 3);
            entity.Property(p => p.MakingChargeValue).HasPrecision(18, 2);
            entity.Property(p => p.StoneValuation).HasPrecision(18, 2);

            entity.HasOne(p => p.Branch)
                .WithMany()
                .HasForeignKey(p => p.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.StorageLocation)
                .WithMany(l => l.Pieces)
                .HasForeignKey(p => p.StorageLocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MetalRate>(entity =>
        {
            entity.Property(m => m.Purity).HasMaxLength(16).IsRequired();
            entity.Property(m => m.RatePerGram).HasPrecision(18, 2);
            entity.HasIndex(m => new { m.BranchId, m.MetalType, m.Purity, m.IsCurrent });
            entity.HasOne(m => m.Branch)
                .WithMany()
                .HasForeignKey(m => m.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Expense>().Property(e => e.Amount).HasPrecision(18, 2);

        modelBuilder.Entity<JewelInvoice>(entity =>
        {
            entity.HasIndex(i => i.InvoiceNumber).IsUnique();
            entity.Property(i => i.SubtotalAmount).HasPrecision(18, 2);
            entity.Property(i => i.DiscountAmount).HasPrecision(18, 2);
            entity.Property(i => i.GstAmount).HasPrecision(18, 2);
            entity.Property(i => i.GrossTotalAmount).HasPrecision(18, 2);
            entity.Property(i => i.OldGoldCreditAmount).HasPrecision(18, 2);
            entity.Property(i => i.NetPayableAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<JewelInvoiceItem>(entity =>
        {
            entity.Property(i => i.GrossWeightGrams).HasPrecision(10, 3);
            entity.Property(i => i.StoneWeightGrams).HasPrecision(10, 3);
            entity.Property(i => i.NetWeightGrams).HasPrecision(10, 3);
            entity.Property(i => i.MetalRateAtSale).HasPrecision(18, 2);
            entity.Property(i => i.MetalValue).HasPrecision(18, 2);
            entity.Property(i => i.MakingCharged).HasPrecision(18, 2);
            entity.Property(i => i.StoneValuation).HasPrecision(18, 2);
            entity.Property(i => i.DiscountAmount).HasPrecision(18, 2);
            entity.Property(i => i.GstPercent).HasPrecision(5, 2);
            entity.Property(i => i.GstAmount).HasPrecision(18, 2);
            entity.Property(i => i.LineTotal).HasPrecision(18, 2);

            entity.HasOne(i => i.Piece)
                .WithMany()
                .HasForeignKey(i => i.PieceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoicePayment>().Property(p => p.Amount).HasPrecision(18, 2);

        modelBuilder.Entity<OldGoldExchange>(entity =>
        {
            entity.Property(o => o.GrossWeightGrams).HasPrecision(10, 3);
            entity.Property(o => o.PurityPercent).HasPrecision(5, 2);
            entity.Property(o => o.NetWeightGrams).HasPrecision(10, 3);
            entity.Property(o => o.ExchangeRatePerGram).HasPrecision(18, 2);
            entity.Property(o => o.EvaluatedAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<CustomRepairJob>(entity =>
        {
            entity.HasIndex(j => j.JobNumber).IsUnique();
            entity.Property(j => j.EstimatedWeightGrams).HasPrecision(10, 3);
            entity.Property(j => j.AdvancePaid).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PieceCustodyLog>(entity =>
        {
            entity.HasOne(c => c.FromLocation)
                .WithMany()
                .HasForeignKey(c => c.FromLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.ToLocation)
                .WithMany()
                .HasForeignKey(c => c.ToLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Piece)
                .WithMany(p => p.CustodyLogs)
                .HasForeignKey(c => c.PieceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RfidAuditSession>(entity =>
        {
            entity.HasOne(s => s.Branch)
                .WithMany()
                .HasForeignKey(s => s.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.StorageLocation)
                .WithMany()
                .HasForeignKey(s => s.StorageLocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RfidAuditLog>(entity =>
        {
            entity.Property(l => l.RfidEpc).HasMaxLength(64).IsRequired();
            entity.HasOne(l => l.Piece)
                .WithMany()
                .HasForeignKey(l => l.PieceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserBranch>(entity =>
        {
            entity.HasOne(ub => ub.Branch)
                .WithMany(b => b.UserBranches)
                .HasForeignKey(ub => ub.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
