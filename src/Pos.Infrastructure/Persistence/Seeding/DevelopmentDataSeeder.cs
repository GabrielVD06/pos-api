using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pos.Application.Common;
using Pos.Application.Common.Interfaces;
using Pos.Domain.Entities;
using Pos.Domain.Enums;
using Pos.Infrastructure.Authorization;
using Pos.Infrastructure.Services;

namespace Pos.Infrastructure.Persistence.Seeding;

public static class DevelopmentDataSeeder
{
    private static Guid ChildId(int family, int index) =>
        Guid.Parse($"00000000-0000-400{family}-8000-{index:D12}");

    private const int PurchaseLineGuidFamily = 3;
    private const int SalesLineGuidFamily = 4;
    private const int ReservationTableGuidFamily = 5;

    public static async Task SeedAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ILogger logger,
        ICurrentTenantContext? tenantContext = null,
        IHostEnvironment? hostEnvironment = null,
        IProductImageStorage? productImageStorage = null,
        CancellationToken cancellationToken = default)
    {
        Guid? previousTenantId = tenantContext?.TenantId;
        if (tenantContext is not null)
            tenantContext.TenantId = DevelopmentSeedIds.TenantId;

        try
        {
            await SeedCoreAsync(db, passwordHasher, logger, hostEnvironment, productImageStorage, cancellationToken);

            // SaveChanges stamps ITenantScoped rows with the current tenant. Clear it so
            // pharmacy/clothing keep their own TenantId values.
            if (tenantContext is not null)
                tenantContext.TenantId = null;

            await RetailExtraTenantsSeeder.SeedAsync(db, passwordHasher, logger, cancellationToken);
            await CatalogVariantsDemoSeeder.SeedAsync(db, logger, cancellationToken);
        }
        finally
        {
            if (tenantContext is not null)
                tenantContext.TenantId = previousTenantId;
        }
    }

    private static async Task SeedCoreAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ILogger logger,
        IHostEnvironment? hostEnvironment,
        IProductImageStorage? productImageStorage,
        CancellationToken cancellationToken)
    {
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Slug == DevelopmentSeedIds.TenantSlug, cancellationToken))
        {
            await EnsureDemoRoleUsersAsync(db, passwordHasher, DevelopmentSeedIds.TenantId, logger, cancellationToken);
            await EnsureOwnerLoginAsync(db, passwordHasher, DevelopmentSeedIds.TenantId, cancellationToken);
            logger.LogInformation(
                "Development seed skipped: tenant '{Slug}' already exists. Login {Email}.",
                DevelopmentSeedIds.TenantSlug,
                DevelopmentSeedIds.AdminEmail);
            return;
        }

        var tenantId = DevelopmentSeedIds.TenantId;
        var utc = DateTime.UtcNow;

        await SeedIdentityAsync(db, passwordHasher, tenantId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await SeedCatalogAsync(db, tenantId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        if (hostEnvironment is not null && productImageStorage is not null)
        {
            await DevelopmentSeedAssets.ApplyProductImagesAsync(
                db,
                tenantId,
                hostEnvironment,
                productImageStorage,
                logger,
                cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        await SeedProcurementAsync(db, tenantId, utc, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await SeedOperationsAsync(db, tenantId, utc, cancellationToken);
        await SeedSalesAsync(db, tenantId, utc, cancellationToken);
        await SeedStaffAsync(db, tenantId, cancellationToken);
        await SeedOpenShiftAsync(db, tenantId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Development seed completed for '{Slug}'. Logins (password {Password}): admin {AdminEmail}, manager {ManagerEmail}, seller {WaitressEmail}, cashier {CashierEmail}",
            DevelopmentSeedIds.TenantSlug,
            DevelopmentSeedIds.AdminPassword,
            DevelopmentSeedIds.AdminEmail,
            DevelopmentSeedIds.ManagerEmail,
            DevelopmentSeedIds.WaitressEmail,
            DevelopmentSeedIds.CashierEmail);
    }

    private static async Task SeedIdentityAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        await db.Tenants.AddAsync(
            new Tenant
            {
                Id = tenantId,
                Name = "Tienda Demo",
                Slug = DevelopmentSeedIds.TenantSlug,
                TimeZoneId = "America/Bogota",
                CurrencyCode = "COP",
                IsActive = true,
            },
            cancellationToken);

        await db.TenantSettings.AddAsync(
            new TenantSettings
            {
                TenantId = tenantId,
                MaxDiscountPercent = 15m,
                TradeName = "Tienda Demo",
                LegalName = "Tienda Demo S.A.S.",
                TaxId = "900000001",
                AddressLine = "Calle 18 # 25-10",
                City = "Pasto",
                Phone = "3000000000",
                OperationalDayCutoffHour = 0,
                ImpoconsumoPercent = 0,
                InventoryEnabled = false,
                StockControlMode = StockControlMode.ProductUnits,
            },
            cancellationToken);

        await db.Users.AddAsync(
            new User
            {
                Id = DevelopmentSeedIds.AdminUserId,
                Email = DevelopmentSeedIds.AdminEmail,
                NormalizedEmail = DevelopmentSeedIds.AdminEmail.ToUpperInvariant(),
                PasswordHash = passwordHasher.Hash(DevelopmentSeedIds.AdminPassword),
                DisplayName = "Iván Villota",
            },
            cancellationToken);

        var roles = new[]
        {
            new Role { Id = DevelopmentSeedIds.AdministratorRoleId, TenantId = tenantId, Name = SystemRoles.Administrator, NormalizedName = "ADMINISTRATOR" },
            new Role { Id = DevelopmentSeedIds.ManagerRoleId, TenantId = tenantId, Name = SystemRoles.Manager, NormalizedName = "MANAGER" },
            new Role { Id = DevelopmentSeedIds.WaitressRoleId, TenantId = tenantId, Name = SystemRoles.Waitress, NormalizedName = "WAITRESS" },
            new Role { Id = DevelopmentSeedIds.CashierRoleId, TenantId = tenantId, Name = SystemRoles.Cashier, NormalizedName = "CASHIER" },
        };
        await db.Roles.AddRangeAsync(roles, cancellationToken);

        await db.Users.AddRangeAsync(
            [
                new User
                {
                    Id = DevelopmentSeedIds.ManagerUserId,
                    Email = DevelopmentSeedIds.ManagerEmail,
                    NormalizedEmail = DevelopmentSeedIds.ManagerEmail.ToUpperInvariant(),
                    PasswordHash = passwordHasher.Hash(DevelopmentSeedIds.AdminPassword),
                    DisplayName = "Administrator demo",
                },
                new User
                {
                    Id = DevelopmentSeedIds.WaitressUserId,
                    Email = DevelopmentSeedIds.WaitressEmail,
                    NormalizedEmail = DevelopmentSeedIds.WaitressEmail.ToUpperInvariant(),
                    PasswordHash = passwordHasher.Hash(DevelopmentSeedIds.AdminPassword),
                    DisplayName = "Vendedor demo",
                },
                new User
                {
                    Id = DevelopmentSeedIds.CashierUserId,
                    Email = DevelopmentSeedIds.CashierEmail,
                    NormalizedEmail = DevelopmentSeedIds.CashierEmail.ToUpperInvariant(),
                    PasswordHash = passwordHasher.Hash(DevelopmentSeedIds.AdminPassword),
                    DisplayName = "Cajero demo",
                },
            ],
            cancellationToken);

        var tenantUser = new TenantUser
        {
            Id = DevelopmentSeedIds.AdminTenantUserId,
            TenantId = tenantId,
            UserId = DevelopmentSeedIds.AdminUserId,
            IsActive = true,
        };
        tenantUser.TenantUserRoles.Add(
            new TenantUserRole
            {
                Id = Guid.Parse("a1000007-0007-4007-8007-000000000007"),
                TenantId = tenantId,
                TenantUserId = tenantUser.Id,
                RoleId = DevelopmentSeedIds.AdministratorRoleId,
            });
        await db.TenantUsers.AddAsync(tenantUser, cancellationToken);

        var managerTenantUser = new TenantUser
        {
            Id = DevelopmentSeedIds.ManagerTenantUserId,
            TenantId = tenantId,
            UserId = DevelopmentSeedIds.ManagerUserId,
            IsActive = true,
        };
        managerTenantUser.TenantUserRoles.Add(
            new TenantUserRole
            {
                Id = Guid.Parse("a1000012-0018-4018-8018-000000000012"),
                TenantId = tenantId,
                TenantUserId = managerTenantUser.Id,
                RoleId = DevelopmentSeedIds.ManagerRoleId,
            });
        await db.TenantUsers.AddAsync(managerTenantUser, cancellationToken);

        var waitressTenantUser = new TenantUser
        {
            Id = DevelopmentSeedIds.WaitressTenantUserId,
            TenantId = tenantId,
            UserId = DevelopmentSeedIds.WaitressUserId,
            IsActive = true,
        };
        waitressTenantUser.TenantUserRoles.Add(
            new TenantUserRole
            {
                Id = Guid.Parse("a1000013-0019-4019-8019-000000000013"),
                TenantId = tenantId,
                TenantUserId = waitressTenantUser.Id,
                RoleId = DevelopmentSeedIds.WaitressRoleId,
            });
        await db.TenantUsers.AddAsync(waitressTenantUser, cancellationToken);

        var cashierTenantUser = new TenantUser
        {
            Id = DevelopmentSeedIds.CashierTenantUserId,
            TenantId = tenantId,
            UserId = DevelopmentSeedIds.CashierUserId,
            IsActive = true,
        };
        cashierTenantUser.TenantUserRoles.Add(
            new TenantUserRole
            {
                Id = Guid.Parse("a1000014-0020-4020-8020-000000000014"),
                TenantId = tenantId,
                TenantUserId = cashierTenantUser.Id,
                RoleId = DevelopmentSeedIds.CashierRoleId,
            });
        await db.TenantUsers.AddAsync(cashierTenantUser, cancellationToken);
    }

    /// <summary>
    /// Adds demo manager/waitress/cashier accounts when the tenant already exists (e.g. after RBAC migrations).
    /// </summary>
    private static async Task EnsureDemoRoleUsersAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        Guid tenantId,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var rolesByName = await db.Roles.IgnoreQueryFilters()
            .Where(r => r.TenantId == tenantId)
            .ToDictionaryAsync(r => r.Name, r => r.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var demoAccounts = new (Guid UserId, string Email, string DisplayName, Guid TenantUserId, string RoleName, Guid TenantUserRoleId)[]
        {
            (
                DevelopmentSeedIds.ManagerUserId,
                DevelopmentSeedIds.ManagerEmail,
                "Administrator demo",
                DevelopmentSeedIds.ManagerTenantUserId,
                SystemRoles.Manager,
                Guid.Parse("a1000012-0018-4018-8018-000000000012")),
            (
                DevelopmentSeedIds.WaitressUserId,
                DevelopmentSeedIds.WaitressEmail,
                "Mesero demo",
                DevelopmentSeedIds.WaitressTenantUserId,
                SystemRoles.Waitress,
                Guid.Parse("a1000013-0019-4019-8019-000000000013")),
            (
                DevelopmentSeedIds.CashierUserId,
                DevelopmentSeedIds.CashierEmail,
                "Cajero demo",
                DevelopmentSeedIds.CashierTenantUserId,
                SystemRoles.Cashier,
                Guid.Parse("a1000014-0020-4020-8020-000000000014")),
        };

        var added = 0;
        foreach (var account in demoAccounts)
        {
            if (!rolesByName.TryGetValue(account.RoleName, out var roleId))
                continue;

            var userExists = await db.Users.IgnoreQueryFilters()
                .AnyAsync(u => u.Id == account.UserId || u.NormalizedEmail == account.Email.ToUpperInvariant(), cancellationToken);
            if (userExists)
                continue;

            await db.Users.AddAsync(
                new User
                {
                    Id = account.UserId,
                    Email = account.Email,
                    NormalizedEmail = account.Email.ToUpperInvariant(),
                    PasswordHash = passwordHasher.Hash(DevelopmentSeedIds.AdminPassword),
                    DisplayName = account.DisplayName,
                },
                cancellationToken);

            var tenantUser = new TenantUser
            {
                Id = account.TenantUserId,
                TenantId = tenantId,
                UserId = account.UserId,
                IsActive = true,
            };
            tenantUser.TenantUserRoles.Add(
                new TenantUserRole
                {
                    Id = account.TenantUserRoleId,
                    TenantId = tenantId,
                    TenantUserId = tenantUser.Id,
                    RoleId = roleId,
                });
            await db.TenantUsers.AddAsync(tenantUser, cancellationToken);
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Ensured {Count} demo role user(s) for '{Slug}' (password {Password}): manager {ManagerEmail}, waitress {WaitressEmail}, cashier {CashierEmail}",
                added,
                DevelopmentSeedIds.TenantSlug,
                DevelopmentSeedIds.AdminPassword,
                DevelopmentSeedIds.ManagerEmail,
                DevelopmentSeedIds.WaitressEmail,
                DevelopmentSeedIds.CashierEmail);
        }
    }

    private static async Task SeedCatalogAsync(ApplicationDbContext db, Guid tenantId, CancellationToken cancellationToken)
    {
        for (var i = 0; i < DefaultIngredientMovementTypes.All.Length; i++)
        {
            var def = DefaultIngredientMovementTypes.All[i];
            await db.IngredientMovementTypes.AddAsync(
                new IngredientMovementType
                {
                    Id = DevelopmentSeedIds.IngredientMovementTypeIds[i],
                    TenantId = tenantId,
                    Name = def.Name,
                    Description = def.Description,
                    IsInput = def.IsInput,
                    IsActive = true,
                },
                cancellationToken);
        }

        var typeNames = new[]
        {
            "Ropa", "Calzado", "Ferretería", "Hogar", "Abarrotes", "Bebidas", "Papelería", "Limpieza", "Electrónica", "Varios", "Combos",
        };

        for (var i = 0; i < typeNames.Length; i++)
        {
            await db.ProductTypes.AddAsync(
                new ProductType
                {
                    Id = DevelopmentSeedIds.ProductTypeIds[i],
                    TenantId = tenantId,
                    Name = typeNames[i],
                    Description = $"Categoría: {typeNames[i]}",
                    IsActive = true,
                },
                cancellationToken);
        }

        var products = new (string Name, int TypeIndex, decimal Price, string Barcode, string Sku, string Brand, string? Size, string? Color, decimal Stock, decimal MinStock, decimal Tax, decimal Cost)[]
        {
            ("Camiseta básica", 0, 45000m, "7701000000001", "CAM-BLA-M", "Básica", "M", "Blanco", 24m, 6m, 19m, 22000m),
            ("Jean clásico", 0, 89000m, "7701000000002", "JEAN-AZ-32", "Denim", "32", "Azul", 16m, 4m, 19m, 48000m),
            ("Tenis urbanos", 1, 159000m, "7701000000003", "TEN-NEG-40", "Urbana", "40", "Negro", 10m, 2m, 19m, 90000m),
            ("Martillo de uña 16 oz", 2, 32000m, "7701000000004", "MART-16", "Acero", null, null, 20m, 4m, 19m, 16000m),
            ("Bombillo LED 9W", 3, 12000m, "7701000000005", "LED-9W", "LuzCasa", null, "Blanco", 40m, 8m, 19m, 5500m),
            ("Arroz 500 g", 4, 4500m, "7701000000006", "ARR-500", "Cosecha", null, null, 60m, 12m, 5m, 2800m),
            ("Agua 600 ml", 5, 2500m, "7701000000007", "AGU-600", "Manantial", null, null, 48m, 12m, 19m, 900m),
            ("Cuaderno rayado", 6, 8000m, "7701000000008", "CUA-100", "Escolar", null, null, 30m, 6m, 19m, 3500m),
            ("Detergente 1 kg", 7, 15000m, "7701000000009", "DET-1K", "Brillo", null, null, 24m, 6m, 19m, 8000m),
            ("Cable USB", 8, 18000m, "7701000000010", "USB-1M", "Conecta", null, "Negro", 25m, 5m, 19m, 7000m),
            ("Cinta métrica 5 m", 2, 14000m, "7701000000011", "CIN-5M", "Medida", null, "Amarillo", 18m, 4m, 19m, 6500m),
            ("Gaseosa 400 ml", 5, 4000m, "7701000000012", "GAS-400", "Fresca", null, null, 36m, 12m, 19m, 1800m),
            ("Bolsa reutilizable", 9, 6000m, "7701000000013", "BOL-VER", "Eco", null, "Verde", 40m, 8m, 19m, 2000m),
        };

        for (var i = 0; i < products.Length; i++)
        {
            var item = products[i];
            await db.Products.AddAsync(
                new Product
                {
                    Id = DevelopmentSeedIds.ProductIds[i],
                    TenantId = tenantId,
                    ProductTypeId = DevelopmentSeedIds.ProductTypeIds[item.TypeIndex],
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
                },
                cancellationToken);
        }
    }

    private static async Task SeedProcurementAsync(
        ApplicationDbContext db,
        Guid tenantId,
        DateTime utc,
        CancellationToken cancellationToken)
    {
        var providers = new (string Name, string Contact, string Address, string? Phone)[]
        {
            ("Textiles del Sur", "María López", "Calle 18 # 10-20", "602-1001"),
            ("Calzado Andino", "Jaime Chen", "Av. Panamericana 88", "602-1002"),
            ("Ferretería Mayorista", "Alex Rivera", "Carrera 27 # 18-45", "602-1003"),
            ("Hogar y Luz", "Sofía Neri", "Calle 20 # 9-12", "602-1004"),
            ("Abarrotes La Cosecha", "Tomás Walsh", "Bodega 200, vía oriente", "602-1005"),
            ("Papelería Central", "Elena Rossi", "Calle 19 # 25-03", "602-1006"),
            ("Limpieza Express", "Omar Hassan", "Av. de los Estudiantes 77", "602-1007"),
            ("Electrónica Pacífico", "Pat Kim", "Centro comercial Sebastián", "602-1008"),
            ("Bebidas del Valle", "Ana Silva", "Carrera 26 # 14-10", "602-1009"),
            ("Distribuidora General", "Chris Park", "Zona industrial", "602-1010"),
        };

        for (var i = 0; i < providers.Length; i++)
        {
            var (name, contact, address, phone) = providers[i];
            await db.Providers.AddAsync(
                new Provider
                {
                    Id = DevelopmentSeedIds.ProviderIds[i],
                    TenantId = tenantId,
                    Name = name,
                    ContactName = contact,
                    Address = address,
                    Phone = phone,
                    Email = $"orders+{i + 1}@demo-supplier.example",
                    IsActive = true,
                },
                cancellationToken);
        }

        var purchaseSpecs = new (int ProviderIndex, string Bill, int DaysAgo, (int Product, decimal Qty, decimal Price)[] Lines)[]
        {
            (0, "TC-2026-001", 30, [(0, 20m, 22000m), (1, 12m, 48000m)]),
            (1, "CA-2026-014", 28, [(2, 8m, 90000m)]),
            (2, "FM-2026-088", 25, [(3, 15m, 16000m), (10, 10m, 6500m)]),
            (3, "HL-2026-033", 22, [(4, 30m, 5500m)]),
            (4, "AB-2026-201", 20, [(5, 40m, 2800m)]),
            (8, "BV-2026-045", 18, [(6, 48m, 900m), (11, 36m, 1800m)]),
            (5, "PC-2026-012", 15, [(7, 24m, 3500m)]),
            (6, "LE-2026-007", 12, [(8, 20m, 8000m)]),
            (7, "EP-2026-019", 10, [(9, 16m, 7000m)]),
            (9, "DG-2026-500", 5, [(12, 30m, 2000m), (0, 10m, 21000m)]),
        };

        var productEntities = await db.Products
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        if (productEntities.Count != DevelopmentSeedIds.ProductIds.Length)
        {
            throw new InvalidOperationException(
                $"Seed expected {DevelopmentSeedIds.ProductIds.Length} products in the database, found {productEntities.Count}.");
        }

        for (var p = 0; p < purchaseSpecs.Length; p++)
        {
            var (providerIndex, bill, daysAgo, lineSpecs) = purchaseSpecs[p];
            var purchaseId = DevelopmentSeedIds.PurchaseIds[p];
            decimal subtotal = 0;
            var lineEntities = new List<PurchaseLine>();

            for (var l = 0; l < lineSpecs.Length; l++)
            {
                var (productIndex, qty, price) = lineSpecs[l];
                var productId = DevelopmentSeedIds.ProductIds[productIndex];
                var lineTotal = qty * price;
                subtotal += lineTotal;

                lineEntities.Add(
                    new PurchaseLine
                    {
                        Id = ChildId(PurchaseLineGuidFamily, p * 10 + l + 1),
                        TenantId = tenantId,
                        PurchaseId = purchaseId,
                        ProductId = productId,
                        Quantity = qty,
                        UnitPrice = price,
                        LineTotal = lineTotal,
                    });
            }

            subtotal = decimal.Round(subtotal, 0, MidpointRounding.AwayFromZero);
            var tax = decimal.Round(subtotal * 0.19m, 0, MidpointRounding.AwayFromZero);

            var purchasedAt = utc.AddDays(-daysAgo);
            // Mitad al contado (misma fecha); mitad a crédito (pago un mes después).
            var paymentAt = p < purchaseSpecs.Length / 2 ? purchasedAt : purchasedAt.AddMonths(1);

            await db.Purchases.AddAsync(
                new Purchase
                {
                    Id = purchaseId,
                    TenantId = tenantId,
                    ProviderId = DevelopmentSeedIds.ProviderIds[providerIndex],
                    BillNumber = bill,
                    PurchasedAtUtc = purchasedAt,
                    PaymentDateUtc = paymentAt,
                    Subtotal = subtotal,
                    TaxAmount = tax,
                    Total = subtotal + tax,
                    Notes = "Compra de mercancía de demostración",
                },
                cancellationToken);

            await db.PurchaseLines.AddRangeAsync(lineEntities, cancellationToken);

            foreach (var line in lineEntities)
            {
                if (line.ProductId is not { } productId
                    || !productEntities.TryGetValue(productId, out var product))
                {
                    throw new InvalidOperationException(
                        $"Seed purchase line references unknown product '{line.ProductId}'.");
                }

                var previousQuantity = product.StockQuantity;
                product.ManualCostPrice = decimal.Round(
                    InventoryCosting.ComputeWeightedAverageUnitCost(
                        previousQuantity,
                        product.ManualCostPrice,
                        line.Quantity,
                        line.UnitPrice),
                    2,
                    MidpointRounding.AwayFromZero);
                product.StockQuantity = InventoryCosting.AddStock(previousQuantity, line.Quantity);
            }
        }
    }

    private static async Task SeedOperationsAsync(
        ApplicationDbContext db,
        Guid tenantId,
        DateTime utc,
        CancellationToken cancellationToken)
    {
        var zones = new[] { "Salón", "Salón", "Salón", "Terraza", "Terraza", "Barra", "Barra", "Privado", "Privado", "Ventana", "Ventana", "Rincón" };
        var capacities = new[] { 2, 2, 4, 4, 6, 2, 4, 8, 10, 2, 4, 6 };

        var layoutIndexByZone = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < DevelopmentSeedIds.DiningTableIds.Length; i++)
        {
            var status = i switch
            {
                >= 4 and <= 6 => ETableStatus.Reserved,
                7 => ETableStatus.Busy,
                _ => ETableStatus.Available,
            };

            var zone = zones[i];
            var zoneIndex = layoutIndexByZone.GetValueOrDefault(zone);
            layoutIndexByZone[zone] = zoneIndex + 1;
            var col = zoneIndex % 4;
            var row = zoneIndex / 4;

            await db.DiningTables.AddAsync(
                new DiningTable
                {
                    Id = DevelopmentSeedIds.DiningTableIds[i],
                    TenantId = tenantId,
                    Code = $"T-{i + 1:00}",
                    Capacity = capacities[i],
                    Zone = zone,
                    LayoutX = 8 + col * 22,
                    LayoutY = 10 + row * 24,
                    Status = status,
                    IsActive = true,
                },
                cancellationToken);
        }

        var customers = new (string Name, string? Email, string? Phone, string? TaxId)[]
        {
            ("Consumidor final", null, null, BillService.DefaultCustomerTaxId),
            ("Ana Martínez", "ana.martinez@example.com", "555-1001", null),
            ("Juan Pérez", "juan.perez@example.com", "555-1002", null),
            ("Li Wei", "li.wei@example.com", "555-1003", null),
            ("Emma Rodríguez", "emma.rodriguez@example.com", "555-1004", null),
            ("Carlos Díaz", "carlos.diaz@example.com", "555-1005", null),
            ("Priya Patel", "priya.patel@example.com", "555-1006", null),
            ("Noah Wilson", "noah.wilson@example.com", "555-1007", null),
            ("Sara Kim", "sara.kim@example.com", "555-1008", null),
            ("Oficina Acme", "oficina@acme.example", "555-1009", null),
        };

        for (var i = 0; i < customers.Length; i++)
        {
            var (name, email, phone, taxId) = customers[i];
            await db.Customers.AddAsync(
                new Customer
                {
                    Id = DevelopmentSeedIds.CustomerIds[i],
                    TenantId = tenantId,
                    Name = name,
                    Email = email,
                    Phone = phone,
                    TaxId = taxId,
                    BirthMonth = i == 1 ? 5 : null,
                    BirthDay = i == 1 ? 14 : null,
                    IsActive = true,
                },
                cancellationToken);
        }

        var reservationSpecs = new (string Contact, int Party, int DaysFromNow, int DurationMin, ReservationStatus Status, int? TableIndex, Guid? CustomerId)[]
        {
            ("Ana Martínez", 2, 1, 120, ReservationStatus.Confirmed, 4, DevelopmentSeedIds.CustomerIds[1]),
            ("Juan Pérez", 4, 1, 90, ReservationStatus.Confirmed, 5, DevelopmentSeedIds.CustomerIds[2]),
            ("Li Wei", 6, 2, 150, ReservationStatus.Pending, 6, DevelopmentSeedIds.CustomerIds[3]),
            ("Emma Rodríguez", 2, 2, 120, ReservationStatus.Confirmed, null, DevelopmentSeedIds.CustomerIds[4]),
            ("Carlos Díaz", 8, 3, 180, ReservationStatus.Confirmed, 8, DevelopmentSeedIds.CustomerIds[5]),
            ("Priya Patel", 3, 0, 90, ReservationStatus.Seated, 7, DevelopmentSeedIds.CustomerIds[6]),
            ("Noah Wilson", 2, -1, 120, ReservationStatus.Completed, null, DevelopmentSeedIds.CustomerIds[7]),
            ("Sara Kim", 4, 4, 120, ReservationStatus.Pending, 9, DevelopmentSeedIds.CustomerIds[8]),
            ("Oficina Acme", 12, 7, 240, ReservationStatus.Confirmed, 8, DevelopmentSeedIds.CustomerIds[9]),
            ("Cliente sin cita", 2, 0, 60, ReservationStatus.Cancelled, null, DevelopmentSeedIds.CustomerIds[0]),
        };

        for (var r = 0; r < reservationSpecs.Length; r++)
        {
            var (contact, party, days, duration, status, tableIndex, customerId) = reservationSpecs[r];
            var start = utc.AddDays(days).AddHours(12 + r);
            var reservationId = DevelopmentSeedIds.ReservationIds[r];

            await db.Reservations.AddAsync(
                new Reservation
                {
                    Id = reservationId,
                    TenantId = tenantId,
                    CustomerId = customerId,
                    ContactName = contact,
                    PartySize = party,
                    StartAtUtc = start,
                    EndAtUtc = start.AddMinutes(duration),
                    Status = status,
                    Notes = "Reserva de demostración",
                },
                cancellationToken);

            if (tableIndex.HasValue)
            {
                await db.ReservationTables.AddAsync(
                    new ReservationTable
                    {
                        Id = ChildId(ReservationTableGuidFamily, r + 1),
                        TenantId = tenantId,
                        ReservationId = reservationId,
                        DiningTableId = DevelopmentSeedIds.DiningTableIds[tableIndex.Value],
                    },
                    cancellationToken);
            }
        }
    }

    private static async Task EnsureOwnerLoginAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var normalized = DevelopmentSeedIds.AdminEmail.ToUpperInvariant();
        var owner = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, cancellationToken);

        if (owner is null)
        {
            owner = await db.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == DevelopmentSeedIds.AdminUserId, cancellationToken);
            if (owner is null)
                return;

            owner.Email = DevelopmentSeedIds.AdminEmail;
            owner.NormalizedEmail = normalized;
            owner.PasswordHash = passwordHasher.Hash(DevelopmentSeedIds.AdminPassword);
            owner.DisplayName = "Iván Villota";
        }

        var businessDate = ColombiaTime.Today();
        var hasOpenShift = await db.CashierShifts.IgnoreQueryFilters().AnyAsync(
            s => s.TenantId == tenantId
                && s.CashierUserId == owner.Id
                && s.BusinessDate == businessDate
                && s.Status == CashierShiftStatus.Open,
            cancellationToken);

        if (!hasOpenShift)
        {
            await db.CashierShifts.AddAsync(
                new CashierShift
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    CashierUserId = owner.Id,
                    Status = CashierShiftStatus.Open,
                    BusinessDate = businessDate,
                    OpenedAtUtc = DateTime.UtcNow,
                    OpeningFloat = 200_000m,
                },
                cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedOpenShiftAsync(
        ApplicationDbContext db,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        await db.CashierShifts.AddAsync(
            new CashierShift
            {
                Id = Guid.Parse("a1000012-0018-4018-8018-000000000012"),
                TenantId = tenantId,
                CashierUserId = DevelopmentSeedIds.AdminUserId,
                Status = CashierShiftStatus.Open,
                BusinessDate = ColombiaTime.Today(),
                OpenedAtUtc = DateTime.UtcNow,
                OpeningFloat = 200_000m,
            },
            cancellationToken);
    }

    private static async Task SeedSalesAsync(
        ApplicationDbContext db,
        Guid tenantId,
        DateTime utc,
        CancellationToken cancellationToken)
    {
        var orderSpecs = new (string Number, SalesOrderStatus Status, Guid? CustomerId, int DaysAgo, (int Product, decimal Qty)[] Lines)[]
        {
            ("SO-1001", SalesOrderStatus.Paid, DevelopmentSeedIds.CustomerIds[1], 2, [(0, 1m), (5, 2m)]),
            ("SO-1002", SalesOrderStatus.Paid, DevelopmentSeedIds.CustomerIds[2], 2, [(3, 2m), (7, 1m)]),
            ("SO-1003", SalesOrderStatus.Open, DevelopmentSeedIds.CustomerIds[3], 0, [(1, 1m), (2, 1m)]),
            ("SO-1004", SalesOrderStatus.Paid, null, 1, [(0, 2m), (9, 1m)]),
            ("SO-1005", SalesOrderStatus.Paid, DevelopmentSeedIds.CustomerIds[5], 3, [(10, 1m), (6, 2m)]),
            ("SO-1006", SalesOrderStatus.Voided, DevelopmentSeedIds.CustomerIds[6], 4, [(4, 1m)]),
            ("SO-1007", SalesOrderStatus.Paid, DevelopmentSeedIds.CustomerIds[7], 5, [(3, 1m), (5, 1m), (8, 1m)]),
            ("SO-1008", SalesOrderStatus.Draft, DevelopmentSeedIds.CustomerIds[8], 0, [(2, 1m)]),
            ("SO-1009", SalesOrderStatus.Paid, DevelopmentSeedIds.CustomerIds[9], 1, [(0, 3m), (1, 2m), (5, 5m)]),
            ("SO-1010", SalesOrderStatus.Paid, DevelopmentSeedIds.CustomerIds[4], 6, [(11, 2m), (7, 2m)]),
        };

        var catalogProducts = await db.Products
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        if (catalogProducts.Count != DevelopmentSeedIds.ProductIds.Length)
        {
            throw new InvalidOperationException(
                $"Seed expected {DevelopmentSeedIds.ProductIds.Length} products in the database, found {catalogProducts.Count}.");
        }

        for (var o = 0; o < orderSpecs.Length; o++)
        {
            var (number, status, customerId, daysAgo, lineSpecs) = orderSpecs[o];
            var orderId = DevelopmentSeedIds.SalesOrderIds[o];
            decimal subtotal = 0;
            decimal taxIncluded = 0;
            var lineEntities = new List<SalesOrderLine>();

            for (var l = 0; l < lineSpecs.Length; l++)
            {
                var (productIndex, qty) = lineSpecs[l];
                var productId = DevelopmentSeedIds.ProductIds[productIndex];
                if (!catalogProducts.TryGetValue(productId, out var product))
                {
                    throw new InvalidOperationException(
                        $"Seed sales line references unknown product '{productId}'.");
                }
                var lineTotal = qty * product.UnitPrice;
                subtotal += lineTotal;
                if (product.TaxPercent > 0)
                    taxIncluded += lineTotal - lineTotal / (1m + product.TaxPercent / 100m);

                lineEntities.Add(
                    new SalesOrderLine
                    {
                        Id = ChildId(SalesLineGuidFamily, o * 10 + l + 1),
                        TenantId = tenantId,
                        SalesOrderId = orderId,
                        ProductId = productId,
                        Quantity = qty,
                        UnitPrice = product.UnitPrice,
                        LineTotal = lineTotal,
                        UnitCostPrice = product.ManualCostPrice,
                    });
            }

            subtotal = decimal.Round(subtotal, 0, MidpointRounding.AwayFromZero);
            var tax = decimal.Round(taxIncluded, 0, MidpointRounding.AwayFromZero);
            var total = subtotal;
            var closedAt = status is SalesOrderStatus.Paid or SalesOrderStatus.Voided
                ? utc.AddDays(-daysAgo)
                : (DateTime?)null;

            await db.SalesOrders.AddAsync(
                new SalesOrder
                {
                    Id = orderId,
                    TenantId = tenantId,
                    CustomerId = customerId,
                    Number = number,
                    Status = status,
                    Subtotal = subtotal,
                    TaxAmount = tax,
                    Total = total,
                    ClosedAtUtc = closedAt,
                },
                cancellationToken);

            await db.SalesOrderLines.AddRangeAsync(lineEntities, cancellationToken);

            var invoiceStatus = status switch
            {
                SalesOrderStatus.Paid => InvoiceStatus.Paid,
                SalesOrderStatus.Voided => InvoiceStatus.Voided,
                SalesOrderStatus.Open => InvoiceStatus.Issued,
                _ => InvoiceStatus.Draft,
            };

            await db.Invoices.AddAsync(
                new Invoice
                {
                    Id = DevelopmentSeedIds.InvoiceIds[o],
                    TenantId = tenantId,
                    SalesOrderId = orderId,
                    CustomerId = customerId ?? DevelopmentSeedIds.CustomerIds[0],
                    Number = $"INV-{number}",
                    Status = invoiceStatus,
                    Subtotal = subtotal,
                    TaxAmount = tax,
                    Total = total,
                    IssuedAtUtc = utc.AddDays(-daysAgo),
                    DueAtUtc = utc.AddDays(-daysAgo + 14),
                },
                cancellationToken);

            if (status == SalesOrderStatus.Paid)
            {
                await db.Payments.AddAsync(
                    new Payment
                    {
                        Id = DevelopmentSeedIds.PaymentIds[o],
                        TenantId = tenantId,
                        SalesOrderId = orderId,
                        InvoiceId = DevelopmentSeedIds.InvoiceIds[o],
                        Amount = total,
                        Method = (o % 3) switch
                        {
                            0 => PaymentMethod.Cash,
                            1 => PaymentMethod.Card,
                            _ => PaymentMethod.Transfer,
                        },
                        Status = PaymentStatus.Completed,
                        ExternalReference = $"PAY-{number}",
                        PaidAtUtc = utc.AddDays(-daysAgo),
                    },
                    cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await SeedCheckoutBillsAsync(db, tenantId, utc, cancellationToken);
    }

    private static async Task SeedCheckoutBillsAsync(
        ApplicationDbContext db,
        Guid tenantId,
        DateTime utc,
        CancellationToken cancellationToken)
    {
        var paidOrderIndexes = new[] { 0, 1, 4 };
        for (var i = 0; i < paidOrderIndexes.Length; i++)
        {
            var o = paidOrderIndexes[i];
            var orderId = DevelopmentSeedIds.SalesOrderIds[o];
            var order = await db.SalesOrders.IgnoreQueryFilters().FirstAsync(s => s.Id == orderId, cancellationToken);
            var billId = DevelopmentSeedIds.BillIds[i];
            var paidAt = utc.AddDays(-(order.ClosedAtUtc.HasValue ? 2 : 1));

            await db.Bills.AddAsync(
                new Bill
                {
                    Id = billId,
                    TenantId = tenantId,
                    CustomerId = order.CustomerId ?? DevelopmentSeedIds.CustomerIds[0],
                    Number = $"BILL-{1001 + i}",
                    Status = BillStatus.Paid,
                    Subtotal = order.Subtotal,
                    DiscountAmount = 0,
                    TipAmount = 0,
                    TaxAmount = order.TaxAmount,
                    Total = order.Total,
                    IssuedAtUtc = paidAt.AddMinutes(-5),
                    PaidAtUtc = paidAt,
                },
                cancellationToken);

            await db.BillSalesOrders.AddAsync(
                new BillSalesOrder
                {
                    TenantId = tenantId,
                    BillId = billId,
                    SalesOrderId = orderId,
                },
                cancellationToken);

            var payment = await db.Payments.IgnoreQueryFilters()
                .FirstAsync(p => p.SalesOrderId == orderId, cancellationToken);
            payment.BillId = billId;
        }
    }

    private static async Task SeedStaffAsync(ApplicationDbContext db, Guid tenantId, CancellationToken cancellationToken)
    {
        var staff = new (string Name, string Title, DateOnly Hired)[]
        {
            ("Dueño demo", "Propietario", new DateOnly(2020, 1, 15)),
            ("Mía Turner", "Gerente general", new DateOnly(2021, 3, 1)),
            ("Diego Álvarez", "Chef ejecutivo", new DateOnly(2019, 6, 10)),
            ("Julie Park", "Sous chef", new DateOnly(2022, 2, 20)),
            ("Sam Ortiz", "Cocinero de línea", new DateOnly(2023, 8, 5)),
            ("Riley Chen", "Mesero/a", new DateOnly(2024, 1, 10)),
            ("Jordan Lee", "Mesero/a", new DateOnly(2024, 4, 18)),
            ("Taylor Brooks", "Anfitrión", new DateOnly(2023, 11, 2)),
            ("Casey Morgan", "Bartender", new DateOnly(2022, 7, 25)),
            ("Quinn Adams", "Lavaplatos", new DateOnly(2025, 1, 8)),
        };

        for (var i = 0; i < staff.Length; i++)
        {
            var (name, title, hired) = staff[i];
            await db.Employees.AddAsync(
                new Employee
                {
                    Id = DevelopmentSeedIds.EmployeeIds[i],
                    TenantId = tenantId,
                    TenantUserId = i == 0 ? DevelopmentSeedIds.AdminTenantUserId : null,
                    FullName = name,
                    JobTitle = title,
                    HiredOn = hired,
                    IsActive = true,
                },
                cancellationToken);
        }
    }
}
