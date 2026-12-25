using JewelFront.Application.Interfaces;
using JewelFront.Domain.Entities;
using JewelFront.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Infrastructure.Persistence;

public static class JewelDbSeeder
{
    public static async Task SeedAsync(JewelDbContext db, IPasswordHasher hasher, CancellationToken ct = default)
    {
        await db.Database.EnsureCreatedAsync(ct);

        if (await db.Stores.AnyAsync(ct))
            return;

        // 1. Store & Flagship Showroom
        var store = new Store
        {
            Code = "JF-MAIN",
            Name = "JewelFront Heritage Jewellers",
            GstNumber = "27AABCJ1234F1Z5",
            Phone = "+91-98200-00001",
            Address = "MG Road Flagship Arcade, Mumbai"
        };
        var branch = new Branch
        {
            Store = store,
            Code = "BR-01",
            Name = "Flagship Showroom - MG Road",
            City = "Mumbai",
            Phone = "+91-98200-00002",
            Address = "Plot 12, Heritage Square"
        };

        db.Stores.Add(store);
        db.Branches.Add(branch);

        // 2. Permissions & 4 RBAC Roles
        var permDefs = new (string Code, string Module, string Desc)[]
        {
            ("rates.read", "Rates", "Read live metal rates"),
            ("rates.write", "Rates", "Update live metal rates"),
            ("catalog.read", "Catalog", "Read designs & serialized pieces"),
            ("catalog.write", "Catalog", "Enroll & edit serialized pieces"),
            ("pos.bill", "POS", "Create POS invoices & resolve RFID scans"),
            ("rfid.audit", "RFID", "Execute handheld & counter RFID audits"),
            ("rfid.transfer", "RFID", "Transfer ornaments between vault and trays"),
            ("rfid.resolve", "RFID", "Resolve misplaced/missing audit discrepancies"),
            ("admin.manage", "Admin", "Manage showrooms, users & policies")
        };

        var permissions = permDefs
            .Select(p => new Permission { Code = p.Code, Module = p.Module, Description = p.Desc })
            .ToList();
        db.Permissions.AddRange(permissions);

        Permission P(string code) => permissions.First(x => x.Code == code);

        var appAdmin = new Role { Name = "AppAdmin", Description = "Global system & cross-showroom administrator" };
        var showroomAdmin = new Role { Name = "ShowroomAdmin", Description = "Showroom, tray, metal rate & discrepancy admin" };
        var counterCashier = new Role { Name = "CounterCashier", Description = "POS billing, counter RFID pad & customer intake" };
        var vaultOperator = new Role { Name = "VaultAuditOperator", Description = "Handheld tray audits, locator & vault transfers" };

        db.Roles.AddRange(appAdmin, showroomAdmin, counterCashier, vaultOperator);

        foreach (var p in permissions)
            db.RolePermissions.Add(new RolePermission { Role = appAdmin, Permission = p });

        foreach (var c in new[] { "rates.read", "rates.write", "catalog.read", "catalog.write", "pos.bill", "rfid.audit", "rfid.transfer", "rfid.resolve" })
            db.RolePermissions.Add(new RolePermission { Role = showroomAdmin, Permission = P(c) });

        foreach (var c in new[] { "rates.read", "catalog.read", "pos.bill" })
            db.RolePermissions.Add(new RolePermission { Role = counterCashier, Permission = P(c) });

        foreach (var c in new[] { "rates.read", "catalog.read", "rfid.audit", "rfid.transfer" })
            db.RolePermissions.Add(new RolePermission { Role = vaultOperator, Permission = P(c) });

        // 3. Dev Users (explicitly documented in docs/ARCHITECTURE.md)
        var adminUser = new User { Store = store, Role = appAdmin, FullName = "System Admin", Email = "admin@jewelfront.local", PasswordHash = hasher.Hash("Admin@12345"), Phone = "9000000001" };
        var showroomUser = new User { Store = store, Role = showroomAdmin, FullName = "Priya Nair", Email = "showroom@jewelfront.local", PasswordHash = hasher.Hash("Showroom@12345"), Phone = "9000000002" };
        var cashierUser = new User { Store = store, Role = counterCashier, FullName = "Rohan Mehta", Email = "cashier@jewelfront.local", PasswordHash = hasher.Hash("Cashier@12345"), Phone = "9000000003" };
        var vaultUser = new User { Store = store, Role = vaultOperator, FullName = "Vikram Rao", Email = "vault@jewelfront.local", PasswordHash = hasher.Hash("Vault@12345"), Phone = "9000000004" };

        db.Users.AddRange(adminUser, showroomUser, cashierUser, vaultUser);
        foreach (var u in new[] { adminUser, showroomUser, cashierUser, vaultUser })
            db.UserBranches.Add(new UserBranch { User = u, Branch = branch });

        // 4. Storage Locations (Vault / Counter / Display Trays)
        var vault = new StorageLocation { Branch = branch, Code = "VLT-01", Name = "Main Strong Room Vault", Type = StorageLocationType.Vault, CustodianUserId = vaultUser.Id };
        var counter1 = new StorageLocation { Branch = branch, Code = "CTR-01", Name = "POS Billing Counter 1", Type = StorageLocationType.Counter, CustodianUserId = cashierUser.Id };
        var trayG01 = new StorageLocation { Branch = branch, Code = "TRY-G01", Name = "Gold Necklace Showcase A", Type = StorageLocationType.Tray, CustodianUserId = showroomUser.Id };
        var trayG02 = new StorageLocation { Branch = branch, Code = "TRY-G02", Name = "Rings & Bangles Tray B", Type = StorageLocationType.Tray, CustodianUserId = showroomUser.Id };
        db.StorageLocations.AddRange(vault, counter1, trayG01, trayG02);

        // 5. Daily Metal Rates
        var rates = new[]
        {
            new MetalRate { StoreId = store.Id, Branch = branch, MetalType = MetalType.Gold, Purity = "24K", RatePerGram = 8450m, UpdatedByUserId = adminUser.Id, IsCurrent = true },
            new MetalRate { StoreId = store.Id, Branch = branch, MetalType = MetalType.Gold, Purity = "22K", RatePerGram = 7750m, UpdatedByUserId = adminUser.Id, IsCurrent = true },
            new MetalRate { StoreId = store.Id, Branch = branch, MetalType = MetalType.Gold, Purity = "18K", RatePerGram = 6340m, UpdatedByUserId = adminUser.Id, IsCurrent = true },
            new MetalRate { StoreId = store.Id, Branch = branch, MetalType = MetalType.Silver, Purity = "999", RatePerGram = 104m, UpdatedByUserId = adminUser.Id, IsCurrent = true },
            new MetalRate { StoreId = store.Id, Branch = branch, MetalType = MetalType.Silver, Purity = "925", RatePerGram = 96m, UpdatedByUserId = adminUser.Id, IsCurrent = true },
            new MetalRate { StoreId = store.Id, Branch = branch, MetalType = MetalType.Platinum, Purity = "950", RatePerGram = 3150m, UpdatedByUserId = adminUser.Id, IsCurrent = true }
        };
        db.MetalRates.AddRange(rates);

        // 6. Categories & Designs
        var catNecklace = new Category { StoreId = store.Id, Code = "NCK", Name = "Necklaces" };
        var catRing = new Category { StoreId = store.Id, Code = "RNG", Name = "Rings" };
        var catBangle = new Category { StoreId = store.Id, Code = "BNG", Name = "Bangles" };
        var catChain = new Category { StoreId = store.Id, Code = "CHN", Name = "Chains" };
        db.Categories.AddRange(catNecklace, catRing, catBangle, catChain);

        var dNecklace = new JewelDesign { Category = catNecklace, StyleCode = "DSN-NCK-01", Name = "Temple Antique Haram", MetalType = MetalType.Gold, DefaultPurity = "22K" };
        var dChoker = new JewelDesign { Category = catNecklace, StyleCode = "DSN-NCK-02", Name = "Kundan Bridal Choker", MetalType = MetalType.Gold, DefaultPurity = "22K" };
        var dRing = new JewelDesign { Category = catRing, StyleCode = "DSN-RNG-01", Name = "Solitaire Halo Ring", MetalType = MetalType.Gold, DefaultPurity = "18K" };
        var dBangle = new JewelDesign { Category = catBangle, StyleCode = "DSN-BNG-01", Name = "Filigree Gold Kada", MetalType = MetalType.Gold, DefaultPurity = "22K" };
        var dChain = new JewelDesign { Category = catChain, StyleCode = "DSN-CHN-01", Name = "Rope Box Chain", MetalType = MetalType.Gold, DefaultPurity = "22K" };
        db.JewelDesigns.AddRange(dNecklace, dChoker, dRing, dBangle, dChain);

        // 7. Sample Serialized Pieces (12 tagged ornaments across Vault & Trays)
        var pieceDefs = new (JewelDesign Design, StorageLocation Loc, string Tag, string Epc, string Huid, MetalType Metal, string Purity, decimal Gross, decimal Stone, MakingChargeType MkType, decimal MkVal, decimal StoneCost, PieceStatus Status)[]
        {
            (dNecklace, trayG01, "JF-G-0001", "E28011700000020260000001", "HUID01", MetalType.Gold, "22K", 42.500m, 2.150m, MakingChargeType.Percent, 14m, 18500m, PieceStatus.InShowcase),
            (dNecklace, trayG01, "JF-G-0002", "E28011700000020260000002", "HUID02", MetalType.Gold, "22K", 36.800m, 0.900m, MakingChargeType.Percent, 13m, 7200m, PieceStatus.InShowcase),
            (dChoker, trayG01, "JF-G-0003", "E28011700000020260000003", "HUID03", MetalType.Gold, "22K", 54.200m, 6.400m, MakingChargeType.Percent, 16m, 42000m, PieceStatus.InShowcase),
            (dChoker, trayG01, "JF-G-0004", "E28011700000020260000004", "HUID04", MetalType.Gold, "22K", 48.100m, 4.250m, MakingChargeType.PerGram, 850m, 29000m, PieceStatus.InShowcase),
            (dRing, trayG02, "JF-G-0005", "E28011700000020260000005", "HUID05", MetalType.Gold, "18K", 4.650m, 0.450m, MakingChargeType.Flat, 4500m, 55000m, PieceStatus.InShowcase),
            (dRing, trayG02, "JF-G-0006", "E28011700000020260000006", "HUID06", MetalType.Gold, "18K", 3.900m, 0.300m, MakingChargeType.Flat, 3800m, 34000m, PieceStatus.InShowcase),
            (dBangle, trayG02, "JF-G-0007", "E28011700000020260000007", "HUID07", MetalType.Gold, "22K", 26.400m, 0.000m, MakingChargeType.PerGram, 620m, 0m, PieceStatus.InShowcase),
            (dBangle, trayG02, "JF-G-0008", "E28011700000020260000008", "HUID08", MetalType.Gold, "22K", 24.850m, 0.000m, MakingChargeType.Percent, 11m, 0m, PieceStatus.InShowcase),
            (dChain, vault, "JF-G-0009", "E28011700000020260000009", "HUID09", MetalType.Gold, "22K", 18.200m, 0.000m, MakingChargeType.PerGram, 540m, 0m, PieceStatus.InVault),
            (dChain, vault, "JF-G-0010", "E28011700000020260000010", "HUID10", MetalType.Gold, "22K", 12.600m, 0.000m, MakingChargeType.PerGram, 520m, 0m, PieceStatus.InVault),
            (dRing, vault, "JF-G-0011", "E28011700000020260000011", "HUID11", MetalType.Gold, "18K", 5.200m, 0.600m, MakingChargeType.Flat, 5000m, 68000m, PieceStatus.OnApproval),
            (dChain, counter1, "JF-G-0012", "E28011700000020260000012", "HUID12", MetalType.Gold, "22K", 15.000m, 0.000m, MakingChargeType.Percent, 10m, 0m, PieceStatus.Sold)
        };

        foreach (var p in pieceDefs)
        {
            var piece = new JewelPiece
            {
                Design = p.Design,
                Branch = branch,
                StorageLocation = p.Loc,
                TagCode = p.Tag,
                RfidEpc = p.Epc,
                HuidCode = p.Huid,
                MetalType = p.Metal,
                Purity = p.Purity,
                GrossWeightGrams = p.Gross,
                StoneWeightGrams = p.Stone,
                NetWeightGrams = Math.Round(p.Gross - p.Stone, 3),
                MakingChargeType = p.MkType,
                MakingChargeValue = p.MkVal,
                StoneValuation = p.StoneCost,
                Status = p.Status,
                LastSeenAtUtc = DateTime.UtcNow,
                LastSeenDeviceId = "SEED-INIT"
            };
            db.JewelPieces.Add(piece);
            db.PieceCustodyLogs.Add(new PieceCustodyLog
            {
                Piece = piece,
                ToLocation = p.Loc,
                Action = CustodyAction.TagIn,
                PerformedByUserId = showroomUser.Id,
                DeviceId = "SEED-INIT",
                Notes = "Initial Phase 1 seed enrollment"
            });
        }

        // 8. Sample Customer & Karigar
        db.Customers.Add(new Customer
        {
            StoreId = store.Id,
            FullName = "Ananya Deshmukh",
            Phone = "9820112233",
            Email = "ananya@example.com",
            Address = "Bandra West, Mumbai"
        });
        db.Suppliers.Add(new Supplier
        {
            StoreId = store.Id,
            Name = "Royal Karigar Works",
            ContactPerson = "Mahesh Sonar",
            Phone = "9820445566",
            IsKarigar = true
        });

        await db.SaveChangesAsync(ct);
    }
}
