using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Pos.Infrastructure.Identity;
using Pos.Infrastructure.Persistence.Seeding;
using Pos.Tests.Unit.Support;

namespace Pos.Tests.Unit.Infrastructure.Persistence;

public sealed class DevelopmentHistoricalSeedTests
{
    [Fact]
    public async Task SeedAsync_generates_six_months_of_historical_data_once()
    {
        using var fx = new TenantDbFixture();
        var hasher = new BcryptPasswordHasher();

        await DevelopmentDataSeeder.SeedAsync(fx.Db, hasher, NullLogger.Instance, fx.TenantContext);
        await DevelopmentHistoricalDataSeeder.SeedAsync(fx.Db, NullLogger.Instance, fx.TenantContext);

        var historicalOrders = await fx.Db.SalesOrders.IgnoreQueryFilters()
            .CountAsync(s =>
                s.TenantId == DevelopmentSeedIds.TenantId
                && s.Number.StartsWith(DevelopmentHistoricalDataSeeder.HistoricalOrderNumberPrefix));
        var historicalPurchases = await fx.Db.Purchases.IgnoreQueryFilters()
            .CountAsync(p =>
                p.TenantId == DevelopmentSeedIds.TenantId
                && p.BillNumber.StartsWith("HIST-P-"));
        var productCount = await fx.Db.Products.IgnoreQueryFilters()
            .CountAsync(p => p.TenantId == DevelopmentSeedIds.TenantId);
        var sellable = await fx.Db.Products.IgnoreQueryFilters()
            .CountAsync(p =>
                p.TenantId == DevelopmentSeedIds.TenantId
                && p.Barcode != null
                && p.StockQuantity > 0);

        Assert.True(historicalOrders >= 1500);
        Assert.True(historicalPurchases >= 40);
        Assert.True(productCount >= 25);
        Assert.Equal(productCount, sellable);
        Assert.False(await fx.Db.Products.IgnoreQueryFilters().AnyAsync(p => p.Name.Contains("Pizza")));

        var oldest = await fx.Db.SalesOrders.IgnoreQueryFilters()
            .Where(s => s.TenantId == DevelopmentSeedIds.TenantId && s.Number.StartsWith(DevelopmentHistoricalDataSeeder.HistoricalOrderNumberPrefix))
            .MinAsync(s => s.ClosedAtUtc);
        Assert.True(oldest <= DateTime.UtcNow.AddMonths(-5));

        await DevelopmentHistoricalDataSeeder.SeedAsync(fx.Db, NullLogger.Instance, fx.TenantContext);
        var afterSecondRun = await fx.Db.SalesOrders.IgnoreQueryFilters()
            .CountAsync(s =>
                s.TenantId == DevelopmentSeedIds.TenantId
                && s.Number.StartsWith(DevelopmentHistoricalDataSeeder.HistoricalOrderNumberPrefix));
        Assert.Equal(historicalOrders, afterSecondRun);
    }
}
