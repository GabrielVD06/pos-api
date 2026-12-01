using Microsoft.EntityFrameworkCore;
using Pos.Application.Features.Catalog.ProductTypes;
using Pos.Domain.Entities;
using Pos.Infrastructure.Services;
using Pos.Tests.Unit.Support;

namespace Pos.Tests.Unit.Infrastructure.Services;

public sealed class ProductTypeServiceTests
{
    [Fact]
    public async Task SoftDelete_throws_when_active_products_exist()
    {
        using var fx = new TenantDbFixture();
        var typeId = Guid.NewGuid();
        fx.Db.ProductTypes.Add(
            new ProductType
            {
                Id = typeId,
                TenantId = fx.TenantId,
                Name = "Drinks",
                IsActive = true,
            });
        fx.Db.Products.Add(
            new Product
            {
                Id = Guid.NewGuid(),
                TenantId = fx.TenantId,
                ProductTypeId = typeId,
                Name = "Water",
                UnitPrice = 1m,
                IsActive = true,
            });
        await fx.Db.SaveChangesAsync();

        var sut = new ProductTypeService(
            fx.Repository<ProductType>(),
            fx.Repository<Product>(),
            fx.UnitOfWork,
            fx.Mapper);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.SoftDeleteAsync(typeId));
    }
}
