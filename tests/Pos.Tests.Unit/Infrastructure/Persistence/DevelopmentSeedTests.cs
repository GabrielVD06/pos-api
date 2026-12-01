using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Pos.Domain.Enums;
using Pos.Infrastructure.Identity;
using Pos.Infrastructure.Persistence.Seeding;
using Pos.Tests.Unit.Support;

namespace Pos.Tests.Unit.Infrastructure.Persistence;

public sealed class DevelopmentSeedTests
{
    [Fact]
    public void DevelopmentSeedIds_all_guids_are_valid()
    {
        _ = DevelopmentSeedIds.TenantId;
        Assert.Equal(10, DevelopmentSeedIds.IngredientCategoryIds.Length);
        Assert.Equal(5, DevelopmentSeedIds.IngredientMovementTypeIds.Length);
        Assert.Equal(12, DevelopmentSeedIds.IngredientIds.Length);
        Assert.Equal(10, DevelopmentSeedIds.ProviderIds.Length);
        Assert.Equal(11, DevelopmentSeedIds.ProductTypeIds.Length);
        Assert.Equal(13, DevelopmentSeedIds.ProductIds.Length);
    }

    [Fact]
    public async Task SeedAsync_populates_demo_tenant_with_related_data()
    {
        using var fx = new TenantDbFixture();
        var hasher = new BcryptPasswordHasher();

        await DevelopmentDataSeeder.SeedAsync(fx.Db, hasher, NullLogger.Instance, fx.TenantContext);

        var tenant = await fx.Db.Tenants.IgnoreQueryFilters()
            .SingleAsync(t => t.Slug == DevelopmentSeedIds.TenantSlug);
        Assert.Equal("Tienda Demo", tenant.Name);
        Assert.Equal("COP", tenant.CurrencyCode);

        Assert.Equal(0, await fx.Db.Ingredients.IgnoreQueryFilters().CountAsync());
        Assert.Equal(5, await fx.Db.IngredientMovementTypes.IgnoreQueryFilters().CountAsync());
        var baja = await fx.Db.IngredientMovementTypes.IgnoreQueryFilters()
            .SingleAsync(t => t.Name == "Salida por baja");
        Assert.False(baja.IsInput);
        var shirt = await fx.Db.Products.IgnoreQueryFilters()
            .SingleAsync(p => p.Name == "Camiseta básica");
        Assert.Equal("7701000000001", shirt.Barcode);
        Assert.Equal(19m, shirt.TaxPercent);
        Assert.True(shirt.StockQuantity > 0);
        Assert.Equal(EProductType.Resale, shirt.CompositionType);
        Assert.False(await fx.Db.Products.IgnoreQueryFilters().AnyAsync(p => p.Name.Contains("Pizza")));

        var demoUser = await fx.Db.Users.IgnoreQueryFilters()
            .SingleAsync(u => u.Email == DevelopmentSeedIds.DemoTestEmail);
        Assert.True(
            await fx.Db.TenantUsers.IgnoreQueryFilters().AnyAsync(
                tu => tu.UserId == demoUser.Id && tu.TenantId == DevelopmentSeedIds.TenantId));
        Assert.Equal(10, await fx.Db.Purchases.IgnoreQueryFilters().CountAsync());
        Assert.True(await fx.Db.PurchaseLines.IgnoreQueryFilters().AllAsync(l => l.ProductId != null));
        Assert.True(await fx.Db.Products.IgnoreQueryFilters().AnyAsync(p => p.StockQuantity > 0 && p.ManualCostPrice > 0));

        await DevelopmentDataSeeder.SeedAsync(fx.Db, hasher, NullLogger.Instance, fx.TenantContext);
        Assert.Equal(1, await fx.Db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Slug == DevelopmentSeedIds.TenantSlug));
    }
}
