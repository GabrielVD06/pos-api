using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pos.Application.Common;
using Pos.Application.Common.Interfaces;
using Pos.Domain.Common;
using Pos.Domain.Entities;
using Pos.Domain.Enums;
using Pos.Infrastructure.Services;

namespace Pos.Infrastructure.Persistence.Seeding;

/// <summary>
/// Extends the store demo with more merchandise and ~6 months of purchases, sales, bills, and payments.
/// Idempotent: skips when historical orders (prefix HIST-) already exist.
/// </summary>
public static class DevelopmentHistoricalDataSeeder
{
    public const string HistoricalOrderNumberPrefix = "HIST-";

    private const int HistoryDays = 183;
    private const int SeedSalt = 20260601;
    private const int BatchSaveEveryDays = 14;

    private static Guid ExtId(string familyHex, int index) =>
        Guid.Parse($"{familyHex}-{index:0004}-4001-8001-{index:D12}");

    public static async Task SeedAsync(
        ApplicationDbContext db,
        ILogger logger,
        ICurrentTenantContext? tenantContext = null,
        CancellationToken cancellationToken = default)
    {
        var tenant = await db.Tenants.IgnoreQueryFilters()
            .SingleOrDefaultAsync(t => t.Slug == DevelopmentSeedIds.TenantSlug, cancellationToken);
        if (tenant is null)
            return;

        Guid? previousTenantId = tenantContext?.TenantId;
        if (tenantContext is not null)
            tenantContext.TenantId = tenant.Id;

        try
        {
            await SeedCoreAsync(db, tenant.Id, logger, cancellationToken);
        }
        finally
        {
            if (tenantContext is not null)
                tenantContext.TenantId = previousTenantId;
        }
    }

    private static async Task SeedCoreAsync(
        ApplicationDbContext db,
        Guid tenantId,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (await db.SalesOrders.IgnoreQueryFilters()
                .AnyAsync(
                    s => s.TenantId == tenantId && s.Number.StartsWith(HistoricalOrderNumberPrefix),
                    cancellationToken))
        {
            logger.LogInformation(
                "Historical development seed skipped: data already exists for '{Slug}'.",
                DevelopmentSeedIds.TenantSlug);
            return;
        }

        var utcNow = DateTime.UtcNow;
        var rng = new Random(SeedSalt);

        var catalog = await ExtendCatalogAsync(db, tenantId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var context = await LoadOperationalContextAsync(db, tenantId, catalog.AllProductIds, cancellationToken);
        if (context.Customers.Count == 0 || context.Providers.Count == 0)
        {
            logger.LogWarning("Historical seed aborted: missing customers or providers for demo tenant.");
            return;
        }

        var settings = await db.TenantSettings.IgnoreQueryFilters()
            .SingleOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);
        var impoconsumoPercent = settings?.ImpoconsumoPercent ?? 8m;

        var startDay = DateOnly.FromDateTime(utcNow.Date).AddDays(-HistoryDays);
        var dianConsecutive = settings?.DianNextConsecutive ?? 1000;
        var orderSeq = 1;
        var purchaseSeq = 1;
        var billSeq = 1;
        var daysSinceBatch = 0;

        var timestampPatches = new List<(EntityBase Entity, DateTime CreatedAtUtc)>();
        var shiftsByDate = new Dictionary<DateOnly, CashierShift>();

        logger.LogInformation(
            "Generating ~{Days} days of historical demo data for '{Slug}'…",
            HistoryDays,
            DevelopmentSeedIds.TenantSlug);

        for (var dayOffset = 0; dayOffset < HistoryDays; dayOffset++)
        {
            var businessDate = startDay.AddDays(dayOffset);
            var isWeekend = businessDate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var dayUtc = DateTime.SpecifyKind(businessDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

            if (!shiftsByDate.ContainsKey(businessDate))
            {
                var shift = CreateCashierShift(tenantId, businessDate, dayUtc, rng);
                await db.CashierShifts.AddAsync(shift, cancellationToken);
                shiftsByDate[businessDate] = shift;
            }

            var shiftForDay = shiftsByDate[businessDate];

            if (dayOffset % 3 == 0 || (isWeekend && dayOffset % 2 == 0))
            {
                var purchase = CreatePurchase(
                    tenantId,
                    context,
                    rng,
                    purchaseSeq++,
                    dayUtc.AddHours(rng.Next(8, 11)),
                    timestampPatches);
                await db.Purchases.AddAsync(purchase.Purchase, cancellationToken);
                await db.PurchaseLines.AddRangeAsync(purchase.Lines, cancellationToken);
                ApplyPurchaseStock(purchase.Lines, context.ProductsById);
            }

            var ordersToday = isWeekend ? rng.Next(14, 24) : rng.Next(9, 17);
            for (var o = 0; o < ordersToday; o++)
            {
                var soldAt = dayUtc.AddHours(PickBusinessHour(rng, isWeekend)).AddMinutes(rng.Next(0, 59));
                var orderBundle = CreatePaidSale(
                    tenantId,
                    context,
                    catalog,
                    rng,
                    orderSeq++,
                    soldAt,
                    impoconsumoPercent,
                    shiftForDay,
                    ref billSeq,
                    ref dianConsecutive,
                    timestampPatches);

                await db.SalesOrders.AddAsync(orderBundle.Order, cancellationToken);
                await db.SalesOrderLines.AddRangeAsync(orderBundle.Lines, cancellationToken);
                await db.Invoices.AddAsync(orderBundle.Invoice, cancellationToken);
                await db.Payments.AddAsync(orderBundle.Payment, cancellationToken);

                if (orderBundle.Bill is not null)
                {
                    await db.Bills.AddAsync(orderBundle.Bill, cancellationToken);
                    await db.BillLines.AddRangeAsync(orderBundle.BillLines, cancellationToken);
                    await db.BillSalesOrders.AddAsync(orderBundle.BillOrderLink!, cancellationToken);
                    orderBundle.Payment.BillId = orderBundle.Bill.Id;
                    orderBundle.Invoice.BillId = orderBundle.Bill.Id;
                }
            }

            daysSinceBatch++;
            if (daysSinceBatch >= BatchSaveEveryDays || dayOffset == HistoryDays - 1)
            {
                await db.SaveChangesAsync(cancellationToken);
                await ApplyTimestampPatchesAsync(db, timestampPatches, cancellationToken);
                timestampPatches.Clear();
                daysSinceBatch = 0;
            }
        }

        if (settings is not null)
            settings.DianNextConsecutive = dianConsecutive + 1;

        await db.SaveChangesAsync(cancellationToken);

        var historicalOrders = await db.SalesOrders.IgnoreQueryFilters()
            .CountAsync(s => s.TenantId == tenantId && s.Number.StartsWith(HistoricalOrderNumberPrefix), cancellationToken);
        var historicalPurchases = await db.Purchases.IgnoreQueryFilters()
            .CountAsync(p => p.TenantId == tenantId && p.BillNumber.StartsWith("HIST-"), cancellationToken);

        logger.LogInformation(
            "Historical development seed completed for '{Slug}': {Orders} sales orders, {Purchases} purchases, {Products} products total.",
            DevelopmentSeedIds.TenantSlug,
            historicalOrders,
            historicalPurchases,
            catalog.AllProductIds.Count);
    }

    private static async Task ApplyTimestampPatchesAsync(
        ApplicationDbContext db,
        List<(EntityBase Entity, DateTime CreatedAtUtc)> patches,
        CancellationToken cancellationToken)
    {
        if (patches.Count == 0)
            return;

        foreach (var (entity, createdAt) in patches)
        {
            var entry = db.Entry(entity);
            if (entry.State == EntityState.Detached)
                continue;

            entry.Property(nameof(EntityBase.CreatedAtUtc)).CurrentValue = createdAt;
            entry.Property(nameof(EntityBase.UpdatedAtUtc)).CurrentValue = createdAt;
            entry.State = EntityState.Modified;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static int PickBusinessHour(Random rng, bool isWeekend)
    {
        var lunchWeight = isWeekend ? 38 : 32;
        var dinnerWeight = isWeekend ? 42 : 38;
        var roll = rng.Next(100);

        if (roll < 6)
            return rng.Next(10, 12);
        if (roll < 6 + lunchWeight)
            return rng.Next(12, 15);
        if (roll < 6 + lunchWeight + 18)
            return rng.Next(15, 18);
        if (roll < 6 + lunchWeight + 18 + dinnerWeight)
            return rng.Next(18, 22);
        return rng.Next(22, 24);
    }

    private sealed record CatalogSnapshot(
        IReadOnlyList<Guid> AllProductIds,
        IReadOnlyDictionary<Guid, Product> ProductsById,
        IReadOnlyDictionary<Guid, string> ProductTypeNames);

    private sealed record OperationalContext(
        IReadOnlyList<Customer> Customers,
        IReadOnlyList<Provider> Providers,
        IReadOnlyList<DiningTable> Tables,
        IReadOnlyDictionary<Guid, Product> ProductsById,
        Guid CashierUserId);

    private static async Task<CatalogSnapshot> ExtendCatalogAsync(
        ApplicationDbContext db,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var productTypes = await db.ProductTypes.IgnoreQueryFilters()
            .Where(t => t.TenantId == tenantId)
            .ToDictionaryAsync(t => t.Name, t => t, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var existingProducts = await db.Products.IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId)
            .ToDictionaryAsync(p => p.Name, p => p, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var newProducts = new (string Name, string TypeName, decimal Price)[]
        {
            ("Camisa oxford azul", "Ropa", 79000m),
            ("Pantalón cargo", "Ropa", 99000m),
            ("Medias deportivas", "Ropa", 12000m),
            ("Bota de trabajo", "Calzado", 189000m),
            ("Destornillador de estrella", "Ferretería", 15000m),
            ("Caja de tornillos", "Ferretería", 18000m),
            ("Candado 40 mm", "Ferretería", 22000m),
            ("Toalla de manos", "Hogar", 16000m),
            ("Aceite vegetal 1 L", "Abarrotes", 14000m),
            ("Café molido 250 g", "Abarrotes", 18000m),
            ("Jugo de naranja 1 L", "Bebidas", 7000m),
            ("Resma de papel", "Papelería", 22000m),
            ("Jabón en barra", "Limpieza", 4500m),
            ("Pilas AA pack 4", "Electrónica", 11000m),
            ("Cargador de pared", "Electrónica", 28000m),
        };

        var productIndex = 1;

        foreach (var spec in newProducts)
        {
            if (existingProducts.ContainsKey(spec.Name))
                continue;

            if (!productTypes.TryGetValue(spec.TypeName, out var productType))
                productType = productTypes.Values.First();

            var product = new Product
            {
                Id = ExtId("0f000001", productIndex),
                TenantId = tenantId,
                ProductTypeId = productType.Id,
                CompositionType = EProductType.Resale,
                Name = spec.Name,
                Description = $"Mercancía de demostración — {spec.Name}",
                Barcode = $"770200000{productIndex:000}",
                Sku = $"HIST-{productIndex:000}",
                Brand = "Tienda Demo",
                UnitOfMeasure = "und",
                TaxPercent = spec.Name == "Aceite vegetal 1 L" || spec.Name == "Café molido 250 g" ? 5m : 19m,
                StockQuantity = 30m,
                MinStockQuantity = 4m,
                ManualCostPrice = decimal.Round(spec.Price * 0.55m, 0, MidpointRounding.AwayFromZero),
                UnitPrice = spec.Price,
                IsActive = true,
            };
            productIndex++;
            await db.Products.AddAsync(product, cancellationToken);
            existingProducts[spec.Name] = product;
        }

        var allProducts = await db.Products.IgnoreQueryFilters()
            .Include(p => p.ProductType)
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .ToListAsync(cancellationToken);

        return new CatalogSnapshot(
            allProducts.Select(p => p.Id).ToList(),
            allProducts.ToDictionary(p => p.Id),
            allProducts.ToDictionary(p => p.Id, p => p.ProductType?.Name ?? "Otros"));
    }

    private static async Task<OperationalContext> LoadOperationalContextAsync(
        ApplicationDbContext db,
        Guid tenantId,
        IReadOnlyList<Guid> productIds,
        CancellationToken cancellationToken)
    {
        var customers = await db.Customers.IgnoreQueryFilters()
            .Where(c => c.TenantId == tenantId && c.IsActive)
            .ToListAsync(cancellationToken);

        var providers = await db.Providers.IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .ToListAsync(cancellationToken);

        var tables = await db.DiningTables.IgnoreQueryFilters()
            .Where(t => t.TenantId == tenantId && t.IsActive)
            .ToListAsync(cancellationToken);

        var products = await db.Products.IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId && productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return new OperationalContext(
            customers,
            providers,
            tables,
            products,
            DevelopmentSeedIds.CashierUserId);
    }

    private static CashierShift CreateCashierShift(
        Guid tenantId,
        DateOnly businessDate,
        DateTime dayUtc,
        Random rng)
    {
        var opened = dayUtc.AddHours(9).AddMinutes(rng.Next(0, 30));
        var closed = dayUtc.AddHours(23).AddMinutes(rng.Next(0, 45));
        return new CashierShift
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CashierUserId = DevelopmentSeedIds.CashierUserId,
            Status = CashierShiftStatus.Closed,
            BusinessDate = businessDate,
            OpenedAtUtc = opened,
            ClosedAtUtc = closed,
            OpeningFloat = 200_000m,
            ExpectedCash = rng.Next(800_000, 2_500_000),
            CountedCash = rng.Next(800_000, 2_500_000),
            ClosingNotes = "Turno histórico demo",
        };
    }

    private static (Purchase Purchase, List<PurchaseLine> Lines) CreatePurchase(
        Guid tenantId,
        OperationalContext context,
        Random rng,
        int sequence,
        DateTime purchasedAt,
        List<(EntityBase Entity, DateTime CreatedAtUtc)> timestampPatches)
    {
        var provider = context.Providers[rng.Next(context.Providers.Count)];
        var productList = context.ProductsById.Values.ToList();
        var lineCount = rng.Next(2, 5);
        var purchaseId = Guid.NewGuid();
        var lines = new List<PurchaseLine>();
        decimal subtotal = 0;

        var used = new HashSet<Guid>();
        for (var i = 0; i < lineCount && productList.Count > 0; i++)
        {
            var product = productList[rng.Next(productList.Count)];
            if (!used.Add(product.Id))
                continue;

            var qty = rng.Next(4, 24);
            var unitPrice = decimal.Round(product.UnitPrice * rng.Next(45, 70) / 100m, 0, MidpointRounding.AwayFromZero);
            var lineTotal = qty * unitPrice;
            subtotal += lineTotal;

            var line = new PurchaseLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseId = purchaseId,
                ProductId = product.Id,
                Quantity = qty,
                UnitPrice = unitPrice,
                LineTotal = lineTotal,
            };
            lines.Add(line);
            timestampPatches.Add((line, purchasedAt.AddMinutes(i + 1)));
        }

        subtotal = decimal.Round(subtotal, 0, MidpointRounding.AwayFromZero);
        var tax = decimal.Round(subtotal * 0.19m, 0, MidpointRounding.AwayFromZero);
        var paymentDate = rng.Next(100) < 55 ? purchasedAt : purchasedAt.AddDays(rng.Next(15, 45));

        var purchase = new Purchase
        {
            Id = purchaseId,
            TenantId = tenantId,
            ProviderId = provider.Id,
            BillNumber = $"HIST-P-{sequence:00000}",
            PurchasedAtUtc = purchasedAt,
            PaymentDateUtc = paymentDate,
            Subtotal = subtotal,
            TaxAmount = tax,
            Total = subtotal + tax,
            Notes = "Compra histórica de mercancía",
        };
        timestampPatches.Add((purchase, purchasedAt));

        return (purchase, lines);
    }

    private static void ApplyPurchaseStock(
        IReadOnlyList<PurchaseLine> lines,
        IReadOnlyDictionary<Guid, Product> productsById)
    {
        foreach (var line in lines)
        {
            if (line.ProductId is not { } productId
                || !productsById.TryGetValue(productId, out var product))
                continue;

            product.ManualCostPrice = decimal.Round(
                InventoryCosting.ComputeWeightedAverageUnitCost(
                    product.StockQuantity,
                    product.ManualCostPrice,
                    line.Quantity,
                    line.UnitPrice),
                2,
                MidpointRounding.AwayFromZero);
            product.StockQuantity = InventoryCosting.AddStock(product.StockQuantity, line.Quantity);
        }
    }

    private sealed record PaidSaleBundle(
        SalesOrder Order,
        List<SalesOrderLine> Lines,
        Invoice Invoice,
        Payment Payment,
        Bill? Bill,
        List<BillLine> BillLines,
        BillSalesOrder? BillOrderLink);

    private static PaidSaleBundle CreatePaidSale(
        Guid tenantId,
        OperationalContext context,
        CatalogSnapshot catalog,
        Random rng,
        int sequence,
        DateTime soldAt,
        decimal impoconsumoPercent,
        CashierShift shift,
        ref int billSeq,
        ref int dianConsecutive,
        List<(EntityBase Entity, DateTime CreatedAtUtc)> timestampPatches)
    {
        var orderId = Guid.NewGuid();
        var customer = context.Customers[rng.Next(context.Customers.Count)];
        var lineCount = rng.Next(1, 5);
        var lines = new List<SalesOrderLine>();
        decimal subtotal = 0;
        decimal taxIncluded = 0;

        var productCursor = (sequence + soldAt.Hour) % catalog.AllProductIds.Count;
        for (var l = 0; l < lineCount; l++)
        {
            var productId = catalog.AllProductIds[(productCursor + l * 3 + rng.Next(0, 2)) % catalog.AllProductIds.Count];
            var product = catalog.ProductsById[productId];
            var qty = rng.Next(1, 4);
            var lineTotal = qty * product.UnitPrice;
            subtotal += lineTotal;
            if (product.TaxPercent > 0)
                taxIncluded += lineTotal - lineTotal / (1m + product.TaxPercent / 100m);

            var line = new SalesOrderLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SalesOrderId = orderId,
                ProductId = productId,
                Quantity = qty,
                UnitPrice = product.UnitPrice,
                LineTotal = lineTotal,
                UnitCostPrice = product.ManualCostPrice,
            };
            lines.Add(line);
            timestampPatches.Add((line, soldAt));
        }

        subtotal = decimal.Round(subtotal, 0, MidpointRounding.AwayFromZero);
        _ = impoconsumoPercent;
        var tax = decimal.Round(taxIncluded, 0, MidpointRounding.AwayFromZero);
        var total = subtotal;

        var openedAt = soldAt.AddMinutes(-rng.Next(20, 55));
        var order = new SalesOrder
        {
            Id = orderId,
            TenantId = tenantId,
            CustomerId = customer.Id,
            Number = $"{HistoricalOrderNumberPrefix}{sequence:000000}",
            OpenedAtUtc = openedAt,
            Status = SalesOrderStatus.Paid,
            Subtotal = subtotal,
            TaxAmount = tax,
            Total = total,
            ClosedAtUtc = soldAt,
        };
        timestampPatches.Add((order, openedAt));

        var invoiceId = Guid.NewGuid();
        var invoice = new Invoice
        {
            Id = invoiceId,
            TenantId = tenantId,
            SalesOrderId = orderId,
            CustomerId = customer.Id,
            Number = $"HIST-INV-{sequence:000000}",
            Status = InvoiceStatus.Paid,
            Subtotal = subtotal,
            TaxAmount = tax,
            Total = total,
            IssuedAtUtc = soldAt,
            DueAtUtc = soldAt.AddDays(14),
        };
        timestampPatches.Add((invoice, soldAt));

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SalesOrderId = orderId,
            InvoiceId = invoiceId,
            Amount = total,
            Method = ((sequence + soldAt.Hour) % 3) switch
            {
                0 => PaymentMethod.Cash,
                1 => PaymentMethod.Card,
                _ => PaymentMethod.Transfer,
            },
            Status = PaymentStatus.Completed,
            ExternalReference = $"HIST-PAY-{sequence:000000}",
            PaidAtUtc = soldAt,
            CashierShiftId = shift.Id,
            ProcessedByUserId = context.CashierUserId,
        };
        timestampPatches.Add((payment, soldAt));

        Bill? bill = null;
        List<BillLine> billLines = [];
        BillSalesOrder? billOrderLink = null;

        if (rng.Next(100) < 72)
        {
            var billId = Guid.NewGuid();
            dianConsecutive++;
            bill = new Bill
            {
                Id = billId,
                TenantId = tenantId,
                CustomerId = customer.Id,
                Number = $"HIST-BILL-{billSeq:000000}",
                Status = BillStatus.Paid,
                Subtotal = subtotal,
                DiscountAmount = 0,
                TipAmount = 0,
                TaxAmount = tax,
                Total = total,
                IssuedAtUtc = soldAt.AddMinutes(-3),
                PaidAtUtc = soldAt,
                CashierShiftId = shift.Id,
                ProcessedByUserId = context.CashierUserId,
                DianConsecutiveNumber = dianConsecutive,
                ProcessedByDisplayName = "Cajero demo",
                TableCodesSnapshot = "Mostrador",
                OrderNumbersSnapshot = order.Number,
            };
            timestampPatches.Add((bill, soldAt));

            foreach (var line in lines)
            {
                var product = catalog.ProductsById[line.ProductId];
                var billLine = new BillLine
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BillId = billId,
                    SalesOrderLineId = line.Id,
                    ProductId = line.ProductId,
                    ProductName = product.Name,
                    ProductTypeName = catalog.ProductTypeNames.GetValueOrDefault(line.ProductId, "Otros"),
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    LineTotal = line.LineTotal,
                    ImpoconsumoAmount = catalog.ProductsById.TryGetValue(line.ProductId, out var sold)
                        && sold.TaxPercent > 0
                        ? decimal.Round(
                            line.LineTotal - line.LineTotal / (1m + sold.TaxPercent / 100m),
                            2,
                            MidpointRounding.AwayFromZero)
                        : 0m,
                };
                billLines.Add(billLine);
                timestampPatches.Add((billLine, soldAt));
            }

            billOrderLink = new BillSalesOrder
            {
                TenantId = tenantId,
                BillId = billId,
                SalesOrderId = orderId,
            };

            billSeq++;
        }

        return new PaidSaleBundle(order, lines, invoice, payment, bill, billLines, billOrderLink);
    }
}
