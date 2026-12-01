using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pos.Application.Common;
using Pos.Application.Common.Interfaces;
using Pos.Domain.Entities;
using Pos.Domain.Enums;
using Pos.Infrastructure.Authorization;
using Pos.Infrastructure.Services;

namespace Pos.Infrastructure.Persistence.Seeding;

/// <summary>
/// Extra retail demo tenants: pharmacy and clothing boutique.
/// Idempotent. Shares the store-demo owner email across tenants.
/// </summary>
public static class RetailExtraTenantsSeeder
{
    private static Guid ChildId(string prefix, int index) =>
        Guid.Parse($"{prefix}-{index:0004}-4001-8001-{index:D12}");

    public static async Task SeedAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var owner = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                u => u.NormalizedEmail == DevelopmentSeedIds.AdminEmail.ToUpperInvariant()
                    || u.Id == DevelopmentSeedIds.AdminUserId,
                cancellationToken);

        if (owner is null)
        {
            logger.LogWarning(
                "Retail extra tenants skipped: owner {Email} was not found.",
                DevelopmentSeedIds.AdminEmail);
            return;
        }

        await SeedTenantAsync(
            db,
            passwordHasher,
            logger,
            owner,
            BuildPharmacyBlueprint(),
            cancellationToken);

        await SeedTenantAsync(
            db,
            passwordHasher,
            logger,
            owner,
            BuildClothingBlueprint(),
            cancellationToken);
    }

    private sealed record ProductSpec(
        string Name,
        int TypeIndex,
        decimal Price,
        string Barcode,
        string Sku,
        string Brand,
        string? Size,
        string? Color,
        decimal Stock,
        decimal MinStock,
        decimal Tax,
        decimal Cost);

    private sealed record TenantBlueprint(
        string Slug,
        string Name,
        string TradeName,
        string LegalName,
        string TaxId,
        string Address,
        string City,
        string Phone,
        Guid TenantId,
        Guid AdministratorRoleId,
        Guid ManagerRoleId,
        Guid WaitressRoleId,
        Guid CashierRoleId,
        Guid OwnerTenantUserId,
        Guid ManagerUserId,
        string ManagerEmail,
        Guid ManagerTenantUserId,
        Guid CashierUserId,
        string CashierEmail,
        Guid CashierTenantUserId,
        Guid OpenShiftId,
        Guid[] ProductTypeIds,
        string[] TypeNames,
        ProductSpec[] Products,
        Guid[] ProductIds,
        (string Name, string Contact, string Address, string Phone)[] Providers,
        Guid[] ProviderIds,
        (string Name, string? Email, string? Phone)[] Customers,
        Guid[] CustomerIds,
        Guid[] PurchaseIds,
        (int ProviderIndex, string Bill, int DaysAgo, (int Product, decimal Qty, decimal Price)[] Lines)[] Purchases);

    private static TenantBlueprint BuildPharmacyBlueprint() =>
        new(
            RetailExtraSeedIds.Pharmacy.Slug,
            RetailExtraSeedIds.Pharmacy.Name,
            "Farmacia Demo",
            "Farmacia Demo S.A.S.",
            "900000101",
            "Calle 17 # 22-08",
            "Pasto",
            "3001001001",
            RetailExtraSeedIds.Pharmacy.TenantId,
            RetailExtraSeedIds.Pharmacy.AdministratorRoleId,
            RetailExtraSeedIds.Pharmacy.ManagerRoleId,
            RetailExtraSeedIds.Pharmacy.WaitressRoleId,
            RetailExtraSeedIds.Pharmacy.CashierRoleId,
            RetailExtraSeedIds.Pharmacy.OwnerTenantUserId,
            RetailExtraSeedIds.Pharmacy.ManagerUserId,
            RetailExtraSeedIds.Pharmacy.ManagerEmail,
            RetailExtraSeedIds.Pharmacy.ManagerTenantUserId,
            RetailExtraSeedIds.Pharmacy.CashierUserId,
            RetailExtraSeedIds.Pharmacy.CashierEmail,
            RetailExtraSeedIds.Pharmacy.CashierTenantUserId,
            RetailExtraSeedIds.Pharmacy.OpenShiftId,
            RetailExtraSeedIds.Pharmacy.ProductTypeIds,
            ["Analgésicos", "Antibióticos", "Vitaminas", "Cuidado personal", "Primeros auxilios", "OTC"],
            [
                new("Acetaminofén 500 mg x20", 0, 6500m, "7703000000001", "ACE-500", "Genfar", null, null, 80m, 20m, 0m, 2800m),
                new("Ibuprofeno 400 mg x10", 0, 7800m, "7703000000002", "IBU-400", "MK", null, null, 60m, 15m, 0m, 3200m),
                new("Amoxicilina 500 mg x21", 1, 18500m, "7703000000003", "AMO-500", "La Santé", null, null, 40m, 8m, 0m, 9000m),
                new("Vitamina C 1 g x30", 2, 22000m, "7703000000004", "VIT-C", "Nature's", null, null, 35m, 8m, 19m, 11000m),
                new("Multivitamínico adulto x30", 2, 32000m, "7703000000005", "MULTI", "Centrum", null, null, 28m, 6m, 19m, 16000m),
                new("Jabón antibacterial 120 g", 3, 6500m, "7703000000006", "JAB-120", "Protex", null, null, 50m, 12m, 19m, 2800m),
                new("Alcohol antiséptico 700 ml", 3, 9800m, "7703000000007", "ALC-700", "JGB", null, null, 40m, 10m, 19m, 4200m),
                new("Curitas caja x20", 4, 4500m, "7703000000008", "CUR-20", "Nexcare", null, null, 45m, 10m, 19m, 1800m),
                new("Gasas estériles x10", 4, 7200m, "7703000000009", "GAS-10", "Medic", null, null, 30m, 8m, 19m, 3000m),
                new("Suero oral sobre x5", 5, 5500m, "7703000000010", "SUE-5", "Pedialyte", null, null, 55m, 12m, 0m, 2200m),
                new("Loratadina 10 mg x10", 5, 8900m, "7703000000011", "LOR-10", "Genfar", null, null, 42m, 10m, 0m, 3500m),
                new("Termómetro digital", 4, 28000m, "7703000000012", "TER-DIG", "Omron", null, null, 18m, 4m, 19m, 14000m),
            ],
            RetailExtraSeedIds.Pharmacy.ProductIds,
            [
                ("Distribuidora Farma Sur", "Laura Gómez", "Calle Farmacéutica 12", "602-2101"),
                ("Laboratorios Andinos", "Carlos Ruiz", "Zona industrial 4", "602-2102"),
                ("Cuidado Personal SAS", "Diana Pérez", "Av. Colombia 90", "602-2103"),
            ],
            RetailExtraSeedIds.Pharmacy.ProviderIds,
            [
                ("Consumidor final", null, null),
                ("Clínica San Pedro", "compras@sanpedro.example", "602-2200"),
                ("EPS Demo", "farmacia@eps.example", "602-2201"),
            ],
            RetailExtraSeedIds.Pharmacy.CustomerIds,
            RetailExtraSeedIds.Pharmacy.PurchaseIds,
            [
                (0, "FAR-2026-001", 20, [(0, 100m, 2800m), (1, 80m, 3200m), (2, 40m, 9000m)]),
                (1, "FAR-2026-014", 8, [(3, 40m, 11000m), (4, 30m, 16000m), (10, 50m, 3500m)]),
            ]);

    private static TenantBlueprint BuildClothingBlueprint() =>
        new(
            RetailExtraSeedIds.Clothing.Slug,
            RetailExtraSeedIds.Clothing.Name,
            "Boutique Demo",
            "Boutique Demo S.A.S.",
            "900000201",
            "Calle 19 # 26-15",
            "Pasto",
            "3002002002",
            RetailExtraSeedIds.Clothing.TenantId,
            RetailExtraSeedIds.Clothing.AdministratorRoleId,
            RetailExtraSeedIds.Clothing.ManagerRoleId,
            RetailExtraSeedIds.Clothing.WaitressRoleId,
            RetailExtraSeedIds.Clothing.CashierRoleId,
            RetailExtraSeedIds.Clothing.OwnerTenantUserId,
            RetailExtraSeedIds.Clothing.ManagerUserId,
            RetailExtraSeedIds.Clothing.ManagerEmail,
            RetailExtraSeedIds.Clothing.ManagerTenantUserId,
            RetailExtraSeedIds.Clothing.CashierUserId,
            RetailExtraSeedIds.Clothing.CashierEmail,
            RetailExtraSeedIds.Clothing.CashierTenantUserId,
            RetailExtraSeedIds.Clothing.OpenShiftId,
            RetailExtraSeedIds.Clothing.ProductTypeIds,
            ["Camisetas", "Pantalones", "Vestidos", "Abrigos", "Accesorios", "Calzado"],
            [
                new("Blusa satín", 0, 79000m, "7704000000001", "BLU-SAT-M", "Aura", "M", "Beige", 18m, 4m, 19m, 38000m),
                new("Camiseta oversized", 0, 55000m, "7704000000002", "CAM-OVS-L", "Urban", "L", "Negro", 22m, 5m, 19m, 25000m),
                new("Jean mom fit", 1, 129000m, "7704000000003", "JEA-MOM-28", "Denim Co", "28", "Azul", 14m, 3m, 19m, 62000m),
                new("Pantalón palazzo", 1, 99000m, "7704000000004", "PAN-PAL-S", "Aura", "S", "Arena", 12m, 3m, 19m, 48000m),
                new("Vestido midi floral", 2, 149000m, "7704000000005", "VES-MID-M", "Flor", "M", "Estampado", 10m, 2m, 19m, 72000m),
                new("Vestido corto negro", 2, 119000m, "7704000000006", "VES-COR-S", "Noche", "S", "Negro", 11m, 2m, 19m, 58000m),
                new("Chaqueta denim", 3, 169000m, "7704000000007", "CHA-DEN-M", "Denim Co", "M", "Azul", 9m, 2m, 19m, 85000m),
                new("Saco tejido", 3, 135000m, "7704000000008", "SAC-TEJ-L", "Lana", "L", "Gris", 8m, 2m, 19m, 70000m),
                new("Cinturón cuero", 4, 45000m, "7704000000009", "CIN-CUE-M", "Cuero", "M", "Café", 20m, 4m, 19m, 18000m),
                new("Bolso tote", 4, 89000m, "7704000000010", "BOL-TOT", "Aura", null, "Camel", 15m, 3m, 19m, 42000m),
                new("Ballerinas", 5, 99000m, "7704000000011", "BAL-NEG-37", "Paso", "37", "Negro", 12m, 3m, 19m, 48000m),
                new("Botines chelsea", 5, 189000m, "7704000000012", "BOT-CHE-38", "Paso", "38", "Café", 8m, 2m, 19m, 95000m),
            ],
            RetailExtraSeedIds.Clothing.ProductIds,
            [
                ("Textiles Moda Norte", "Andrea Soto", "Calle Moda 45", "602-3101"),
                ("Calzado Boutique", "Miguel Ávila", "Centro comercial 2", "602-3102"),
                ("Accesorios Premium", "Sofía León", "Av. Panamericana 12", "602-3103"),
            ],
            RetailExtraSeedIds.Clothing.ProviderIds,
            [
                ("Consumidor final", null, null),
                ("María Fernanda López", "maria.lopez@example.com", "3001112233"),
                ("Tienda Aliada", "aliada@example.com", "602-3300"),
            ],
            RetailExtraSeedIds.Clothing.CustomerIds,
            RetailExtraSeedIds.Clothing.PurchaseIds,
            [
                (0, "ROP-2026-001", 18, [(0, 20m, 38000m), (1, 24m, 25000m), (2, 12m, 62000m)]),
                (1, "ROP-2026-009", 6, [(10, 10m, 48000m), (11, 8m, 95000m), (8, 15m, 18000m)]),
            ]);

    private static async Task SeedTenantAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ILogger logger,
        User owner,
        TenantBlueprint blueprint,
        CancellationToken cancellationToken)
    {
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(
                t => t.Slug == blueprint.Slug || t.Id == blueprint.TenantId,
                cancellationToken))
        {
            await EnsureOwnerMembershipAsync(db, owner.Id, blueprint, cancellationToken);
            await EnsureOpenShiftAsync(db, owner.Id, blueprint, cancellationToken);
            logger.LogInformation(
                "Retail tenant '{Slug}' already exists. Owner {Email} ensured.",
                blueprint.Slug,
                owner.Email);
            return;
        }

        db.ChangeTracker.Clear();

        await db.Tenants.AddAsync(
            new Tenant
            {
                Id = blueprint.TenantId,
                Name = blueprint.Name,
                Slug = blueprint.Slug,
                TimeZoneId = "America/Bogota",
                CurrencyCode = "COP",
                IsActive = true,
            },
            cancellationToken);

        await db.TenantSettings.AddAsync(
            new TenantSettings
            {
                TenantId = blueprint.TenantId,
                MaxDiscountPercent = 20m,
                TradeName = blueprint.TradeName,
                LegalName = blueprint.LegalName,
                TaxId = blueprint.TaxId,
                AddressLine = blueprint.Address,
                City = blueprint.City,
                Phone = blueprint.Phone,
                OperationalDayCutoffHour = 0,
                ImpoconsumoPercent = 0,
                InventoryEnabled = false,
                StockControlMode = StockControlMode.ProductUnits,
            },
            cancellationToken);

        await db.Roles.AddRangeAsync(
            [
                new Role
                {
                    Id = blueprint.AdministratorRoleId,
                    TenantId = blueprint.TenantId,
                    Name = SystemRoles.Administrator,
                    NormalizedName = "ADMINISTRATOR",
                },
                new Role
                {
                    Id = blueprint.ManagerRoleId,
                    TenantId = blueprint.TenantId,
                    Name = SystemRoles.Manager,
                    NormalizedName = "MANAGER",
                },
                new Role
                {
                    Id = blueprint.WaitressRoleId,
                    TenantId = blueprint.TenantId,
                    Name = SystemRoles.Waitress,
                    NormalizedName = "WAITRESS",
                },
                new Role
                {
                    Id = blueprint.CashierRoleId,
                    TenantId = blueprint.TenantId,
                    Name = SystemRoles.Cashier,
                    NormalizedName = "CASHIER",
                },
            ],
            cancellationToken);

        var ownerMembership = new TenantUser
        {
            Id = blueprint.OwnerTenantUserId,
            TenantId = blueprint.TenantId,
            UserId = owner.Id,
            IsActive = true,
        };
        ownerMembership.TenantUserRoles.Add(
            new TenantUserRole
            {
                Id = ChildId(blueprint.Slug == RetailExtraSeedIds.Pharmacy.Slug ? "b7000001" : "c7000001", 1),
                TenantId = blueprint.TenantId,
                TenantUserId = ownerMembership.Id,
                RoleId = blueprint.AdministratorRoleId,
            });
        await db.TenantUsers.AddAsync(ownerMembership, cancellationToken);

        await AddStaffUserAsync(
            db,
            passwordHasher,
            blueprint.TenantId,
            blueprint.ManagerUserId,
            blueprint.ManagerEmail,
            "Administrador demo",
            blueprint.ManagerTenantUserId,
            blueprint.ManagerRoleId,
            ChildId(blueprint.Slug == RetailExtraSeedIds.Pharmacy.Slug ? "b7000001" : "c7000001", 2),
            cancellationToken);

        await AddStaffUserAsync(
            db,
            passwordHasher,
            blueprint.TenantId,
            blueprint.CashierUserId,
            blueprint.CashierEmail,
            "Cajero demo",
            blueprint.CashierTenantUserId,
            blueprint.CashierRoleId,
            ChildId(blueprint.Slug == RetailExtraSeedIds.Pharmacy.Slug ? "b7000001" : "c7000001", 3),
            cancellationToken);

        for (var i = 0; i < DefaultIngredientMovementTypes.All.Length; i++)
        {
            var def = DefaultIngredientMovementTypes.All[i];
            await db.IngredientMovementTypes.AddAsync(
                new IngredientMovementType
                {
                    Id = ChildId(blueprint.Slug == RetailExtraSeedIds.Pharmacy.Slug ? "b8000001" : "c8000001", i + 1),
                    TenantId = blueprint.TenantId,
                    Name = def.Name,
                    Description = def.Description,
                    IsInput = def.IsInput,
                    IsActive = true,
                },
                cancellationToken);
        }

        for (var i = 0; i < blueprint.TypeNames.Length; i++)
        {
            await db.ProductTypes.AddAsync(
                new ProductType
                {
                    Id = blueprint.ProductTypeIds[i],
                    TenantId = blueprint.TenantId,
                    Name = blueprint.TypeNames[i],
                    Description = $"Categoría: {blueprint.TypeNames[i]}",
                    IsActive = true,
                },
                cancellationToken);
        }

        var productEntities = new Dictionary<Guid, Product>();
        for (var i = 0; i < blueprint.Products.Length; i++)
        {
            var item = blueprint.Products[i];
            var product = new Product
            {
                Id = blueprint.ProductIds[i],
                TenantId = blueprint.TenantId,
                ProductTypeId = blueprint.ProductTypeIds[item.TypeIndex],
                CompositionType = EProductType.Resale,
                Name = item.Name,
                Description = $"Mercancía de demostración — {item.Name}",
                Barcode = item.Barcode,
                Sku = item.Sku,
                Brand = item.Brand,
                UnitOfMeasure = "und",
                Size = item.Size,
                Color = item.Color,
                StockQuantity = item.Stock,
                MinStockQuantity = item.MinStock,
                TaxPercent = item.Tax,
                ManualCostPrice = item.Cost,
                UnitPrice = item.Price,
                IsActive = true,
            };
            await db.Products.AddAsync(product, cancellationToken);
            productEntities[product.Id] = product;
        }

        for (var i = 0; i < blueprint.Providers.Length; i++)
        {
            var (name, contact, address, phone) = blueprint.Providers[i];
            await db.Providers.AddAsync(
                new Provider
                {
                    Id = blueprint.ProviderIds[i],
                    TenantId = blueprint.TenantId,
                    Name = name,
                    ContactName = contact,
                    Address = address,
                    Phone = phone,
                    Email = $"orders+{i + 1}@{blueprint.Slug}.example",
                    IsActive = true,
                },
                cancellationToken);
        }

        for (var i = 0; i < blueprint.Customers.Length; i++)
        {
            var (name, email, phone) = blueprint.Customers[i];
            await db.Customers.AddAsync(
                new Customer
                {
                    Id = blueprint.CustomerIds[i],
                    TenantId = blueprint.TenantId,
                    Name = name,
                    Email = email,
                    Phone = phone,
                    TaxId = i == 0 ? BillService.DefaultCustomerTaxId : null,
                    IsActive = true,
                },
                cancellationToken);
        }

        for (var p = 0; p < blueprint.Purchases.Length; p++)
        {
            var (providerIndex, bill, daysAgo, lines) = blueprint.Purchases[p];
            var purchaseId = blueprint.PurchaseIds[p];
            decimal subtotal = 0;
            var lineEntities = new List<PurchaseLine>();

            for (var l = 0; l < lines.Length; l++)
            {
                var (productIndex, qty, price) = lines[l];
                var productId = blueprint.ProductIds[productIndex];
                var lineTotal = qty * price;
                subtotal += lineTotal;
                lineEntities.Add(
                    new PurchaseLine
                    {
                        Id = ChildId(blueprint.Slug == RetailExtraSeedIds.Pharmacy.Slug ? "b9000001" : "c9000001", p * 10 + l + 1),
                        TenantId = blueprint.TenantId,
                        PurchaseId = purchaseId,
                        ProductId = productId,
                        Quantity = qty,
                        UnitPrice = price,
                        LineTotal = lineTotal,
                    });
            }

            subtotal = decimal.Round(subtotal, 0, MidpointRounding.AwayFromZero);
            var tax = decimal.Round(subtotal * 0.19m, 0, MidpointRounding.AwayFromZero);
            var purchasedAt = DateTime.UtcNow.AddDays(-daysAgo);

            await db.Purchases.AddAsync(
                new Purchase
                {
                    Id = purchaseId,
                    TenantId = blueprint.TenantId,
                    ProviderId = blueprint.ProviderIds[providerIndex],
                    BillNumber = bill,
                    PurchasedAtUtc = purchasedAt,
                    PaymentDateUtc = purchasedAt,
                    Subtotal = subtotal,
                    TaxAmount = tax,
                    Total = subtotal + tax,
                    Notes = $"Compra de demostración — {blueprint.Name}",
                },
                cancellationToken);

            await db.PurchaseLines.AddRangeAsync(lineEntities, cancellationToken);

            foreach (var line in lineEntities)
            {
                if (line.ProductId is not { } productId
                    || !productEntities.TryGetValue(productId, out var tracked))
                    continue;

                tracked.ManualCostPrice = decimal.Round(
                    InventoryCosting.ComputeWeightedAverageUnitCost(
                        tracked.StockQuantity,
                        tracked.ManualCostPrice,
                        line.Quantity,
                        line.UnitPrice),
                    2,
                    MidpointRounding.AwayFromZero);
                tracked.StockQuantity = InventoryCosting.AddStock(tracked.StockQuantity, line.Quantity);
            }
        }

        await db.CashierShifts.AddAsync(
            new CashierShift
            {
                Id = blueprint.OpenShiftId,
                TenantId = blueprint.TenantId,
                CashierUserId = owner.Id,
                Status = CashierShiftStatus.Open,
                BusinessDate = ColombiaTime.Today(),
                OpenedAtUtc = DateTime.UtcNow,
                OpeningFloat = 150_000m,
            },
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Retail tenant '{Slug}' seeded. Login {Email} / {Password}. Sample barcodes start with {Prefix}.",
            blueprint.Slug,
            owner.Email,
            DevelopmentSeedIds.AdminPassword,
            blueprint.Products[0].Barcode[..6]);
    }

    private static async Task AddStaffUserAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        Guid tenantId,
        Guid userId,
        string email,
        string displayName,
        Guid tenantUserId,
        Guid roleId,
        Guid tenantUserRoleId,
        CancellationToken cancellationToken)
    {
        var normalized = email.ToUpperInvariant();
        if (!await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == userId || u.NormalizedEmail == normalized, cancellationToken))
        {
            await db.Users.AddAsync(
                new User
                {
                    Id = userId,
                    Email = email,
                    NormalizedEmail = normalized,
                    PasswordHash = passwordHasher.Hash(DevelopmentSeedIds.AdminPassword),
                    DisplayName = displayName,
                },
                cancellationToken);
        }

        if (await db.TenantUsers.IgnoreQueryFilters()
                .AnyAsync(tu => tu.Id == tenantUserId || (tu.TenantId == tenantId && tu.UserId == userId), cancellationToken))
            return;

        var tenantUser = new TenantUser
        {
            Id = tenantUserId,
            TenantId = tenantId,
            UserId = userId,
            IsActive = true,
        };
        tenantUser.TenantUserRoles.Add(
            new TenantUserRole
            {
                Id = tenantUserRoleId,
                TenantId = tenantId,
                TenantUserId = tenantUser.Id,
                RoleId = roleId,
            });
        await db.TenantUsers.AddAsync(tenantUser, cancellationToken);
    }

    private static async Task EnsureOwnerMembershipAsync(
        ApplicationDbContext db,
        Guid ownerUserId,
        TenantBlueprint blueprint,
        CancellationToken cancellationToken)
    {
        var exists = await db.TenantUsers.IgnoreQueryFilters()
            .AnyAsync(
                tu => tu.TenantId == blueprint.TenantId && tu.UserId == ownerUserId,
                cancellationToken);
        if (exists)
            return;

        var membership = new TenantUser
        {
            Id = blueprint.OwnerTenantUserId,
            TenantId = blueprint.TenantId,
            UserId = ownerUserId,
            IsActive = true,
        };
        membership.TenantUserRoles.Add(
            new TenantUserRole
            {
                Id = ChildId(blueprint.Slug == RetailExtraSeedIds.Pharmacy.Slug ? "b7000001" : "c7000001", 1),
                TenantId = blueprint.TenantId,
                TenantUserId = membership.Id,
                RoleId = blueprint.AdministratorRoleId,
            });
        await db.TenantUsers.AddAsync(membership, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureOpenShiftAsync(
        ApplicationDbContext db,
        Guid ownerUserId,
        TenantBlueprint blueprint,
        CancellationToken cancellationToken)
    {
        var businessDate = ColombiaTime.Today();
        var hasOpen = await db.CashierShifts.IgnoreQueryFilters().AnyAsync(
            s => s.TenantId == blueprint.TenantId
                && s.CashierUserId == ownerUserId
                && s.BusinessDate == businessDate
                && s.Status == CashierShiftStatus.Open,
            cancellationToken);
        if (hasOpen)
            return;

        await db.CashierShifts.AddAsync(
            new CashierShift
            {
                Id = Guid.NewGuid(),
                TenantId = blueprint.TenantId,
                CashierUserId = ownerUserId,
                Status = CashierShiftStatus.Open,
                BusinessDate = businessDate,
                OpenedAtUtc = DateTime.UtcNow,
                OpeningFloat = 150_000m,
            },
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
