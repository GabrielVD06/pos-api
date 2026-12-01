using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Pos.Application.Common;
using Pos.Application.Common.Interfaces;
using Pos.Application.Common.Models;
using Pos.Application.Features.Procurement.Purchases;
using Pos.Domain.Entities;
using Pos.Domain.Enums;
using Pos.Infrastructure.Common;
using Pos.Infrastructure.Persistence;

namespace Pos.Infrastructure.Services;

public sealed class PurchaseService : IPurchaseService
{
    private readonly IRepository<Purchase> _purchases;
    private readonly IRepository<PurchaseLine> _purchaseLines;
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Ingredient> _ingredients;
    private readonly ApplicationDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public PurchaseService(
        IRepository<Purchase> purchases,
        IRepository<PurchaseLine> purchaseLines,
        IRepository<Provider> providers,
        IRepository<Ingredient> ingredients,
        ApplicationDbContext db,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _purchases = purchases;
        _purchaseLines = purchaseLines;
        _providers = providers;
        _ingredients = ingredients;
        _db = db;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<PurchaseListItemDto>> ListAsync(
        ListQuery query,
        CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = query.Normalize();
        var shaped = PagedEntityQueries.ShapePurchases(_purchases.Query().AsNoTracking(), query);
        var projected = shaped.Select(p => new PurchaseListItemDto
        {
            Id = p.Id,
            ProviderId = p.ProviderId,
            ProviderName = p.Provider.Name,
            BillNumber = p.BillNumber,
            PurchasedAtUtc = p.PurchasedAtUtc,
            PaymentDateUtc = p.PaymentDateUtc,
            Subtotal = p.Subtotal,
            TaxAmount = p.TaxAmount,
            Total = p.Total,
            LineCount = p.Lines.Count,
        });

        var totalCount = await projected.CountAsync(cancellationToken);
        var items = await projected
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PurchaseListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<PurchaseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _purchases.Query()
            .AsNoTracking()
            .Include(p => p.Provider)
            .Include(p => p.Lines)
            .ThenInclude(l => l.Ingredient)
            .Include(p => p.Lines)
            .ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return entity is null ? null : _mapper.Map<PurchaseDto>(entity);
    }

    public async Task<PurchaseDto> CreateAsync(CreatePurchaseDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Lines.Count == 0)
            throw new InvalidOperationException("At least one line item is required.");

        if (dto.Lines.Any(l => l.ProductId is null && l.IngredientId is null))
            throw new InvalidOperationException("Each purchase line needs a product or an ingredient.");

        if (dto.Lines.Any(l => l.ProductId is not null && l.IngredientId is not null))
            throw new InvalidOperationException("A purchase line cannot be both a product and an ingredient.");

        var productIds = dto.Lines.Where(l => l.ProductId is not null).Select(l => l.ProductId!.Value).ToList();
        var ingredientIds = dto.Lines.Where(l => l.IngredientId is not null).Select(l => l.IngredientId!.Value).ToList();
        if (productIds.Distinct().Count() != productIds.Count || ingredientIds.Distinct().Count() != ingredientIds.Count)
            throw new InvalidOperationException("Each product or ingredient can only appear once on a purchase.");

        if (dto.TaxAmount < 0)
            throw new InvalidOperationException("Tax amount cannot be negative.");

        var provider = await _providers.GetByIdAsync(dto.ProviderId, cancellationToken);
        if (provider is null || !provider.IsActive)
            throw new InvalidOperationException("Provider was not found or is inactive.");

        var ingredients = ingredientIds.Count == 0
            ? new List<Ingredient>()
            : await _ingredients.Query().Where(i => ingredientIds.Contains(i.Id)).ToListAsync(cancellationToken);

        if (ingredients.Count != ingredientIds.Distinct().Count())
            throw new InvalidOperationException("One or more ingredients were not found.");

        if (ingredients.Any(i => !i.IsActive))
            throw new InvalidOperationException("All ingredients must be active.");

        var products = productIds.Count == 0
            ? new List<Product>()
            : await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync(cancellationToken);

        if (products.Count != productIds.Distinct().Count())
            throw new InvalidOperationException("One or more products were not found.");

        if (products.Any(p => !p.IsActive))
            throw new InvalidOperationException("All products must be active.");

        var purchasedAt = NormalizeUtc(dto.PurchasedAtUtc ?? DateTime.UtcNow);
        var billNumber = await ResolveBillNumberAsync(dto.BillNumber, purchasedAt, cancellationToken);

        if (await _purchases.Query().AnyAsync(p => p.BillNumber == billNumber, cancellationToken))
            throw new InvalidOperationException("A purchase with this bill number already exists.");

        var ingredientById = ingredients.ToDictionary(i => i.Id);
        var productById = products.ToDictionary(p => p.Id);
        var purchaseId = Guid.NewGuid();
        var lines = new List<PurchaseLine>();
        decimal subtotal = 0;

        foreach (var lineDto in dto.Lines)
        {
            if (lineDto.Quantity <= 0)
                throw new InvalidOperationException("Line quantity must be greater than zero.");

            if (lineDto.UnitPrice < 0)
                throw new InvalidOperationException("Line unit price cannot be negative.");

            var lineTotal = decimal.Round(lineDto.Quantity * lineDto.UnitPrice, 2, MidpointRounding.AwayFromZero);
            subtotal += lineTotal;

            lines.Add(
                new PurchaseLine
                {
                    Id = Guid.NewGuid(),
                    PurchaseId = purchaseId,
                    IngredientId = lineDto.IngredientId,
                    ProductId = lineDto.ProductId,
                    Quantity = lineDto.Quantity,
                    UnitPrice = lineDto.UnitPrice,
                    LineTotal = lineTotal,
                });
        }

        subtotal = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        var taxAmount = decimal.Round(dto.TaxAmount, 2, MidpointRounding.AwayFromZero);
        var total = subtotal + taxAmount;

        var paymentAt = NormalizeUtc(dto.PaymentDateUtc ?? purchasedAt);

        var purchase = new Purchase
        {
            Id = purchaseId,
            ProviderId = dto.ProviderId,
            BillNumber = billNumber,
            PurchasedAtUtc = purchasedAt,
            PaymentDateUtc = paymentAt,
            Subtotal = subtotal,
            TaxAmount = taxAmount,
            Total = total,
            Notes = dto.Notes?.Trim(),
        };

        await _purchases.AddAsync(purchase, cancellationToken);
        await _purchaseLines.AddRangeAsync(lines, cancellationToken);

        var stockMode = await StockControlHelper.GetModeAsync(_db, cancellationToken);
        if (stockMode != StockControlMode.None)
        {
            foreach (var line in lines)
            {
                if (line.ProductId is { } productId)
                {
                    var product = productById[productId];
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
                    _db.Products.Update(product);
                    continue;
                }

                if (line.IngredientId is { } ingredientId && stockMode == StockControlMode.Ingredients)
                {
                    var ingredient = ingredientById[ingredientId];
                    var previousQuantity = ingredient.StockQuantity;
                    var previousUnitCost = ingredient.UnitCost;
                    ingredient.UnitCost = InventoryCosting.ComputeWeightedAverageUnitCost(
                        previousQuantity,
                        previousUnitCost,
                        line.Quantity,
                        line.UnitPrice);
                    ingredient.StockQuantity = InventoryCosting.AddStock(previousQuantity, line.Quantity);
                    _ingredients.Update(ingredient);
                }
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(purchaseId, cancellationToken))!;
    }

    private async Task<bool> IsInventoryEnabledAsync(CancellationToken cancellationToken)
    {
        var enabled = await _db.TenantSettings.AsNoTracking()
            .Select(s => (bool?)s.InventoryEnabled)
            .FirstOrDefaultAsync(cancellationToken);

        // Missing settings row → inventory on (same default as ProductService / checkout).
        return enabled ?? true;
    }

    private async Task<string> ResolveBillNumberAsync(
        string? raw,
        DateTime purchasedAtUtc,
        CancellationToken cancellationToken)
    {
        var trimmed = raw?.Trim() ?? string.Empty;
        if (trimmed.Length > 0)
            return trimmed;

        var autoGenerate = await _db.TenantSettings.AsNoTracking()
            .Select(s => (bool?)s.AutoGeneratePurchaseBillNumbers)
            .FirstOrDefaultAsync(cancellationToken) ?? false;

        if (!autoGenerate)
            throw new InvalidOperationException("Bill number is required.");

        return await GeneratePurchaseBillNumberAsync(purchasedAtUtc, cancellationToken);
    }

    private async Task<string> GeneratePurchaseBillNumberAsync(
        DateTime purchasedAtUtc,
        CancellationToken cancellationToken)
    {
        var dayPrefix = $"COMPRA-{ColombiaTime.Stamp(purchasedAtUtc, "yyyyMMdd")}-";
        var latestNumber = await _purchases.Query()
            .AsNoTracking()
            .Where(p => p.BillNumber.StartsWith(dayPrefix))
            .OrderByDescending(p => p.BillNumber)
            .Select(p => p.BillNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var next = 1;
        if (latestNumber is not null
            && latestNumber.Length > dayPrefix.Length
            && int.TryParse(latestNumber[dayPrefix.Length..], out var parsed)
            && parsed >= 1)
        {
            next = parsed + 1;
        }

        string candidate;
        do
        {
            candidate = $"{dayPrefix}{next:D4}";
            next++;
        }
        while (await _purchases.Query().AnyAsync(p => p.BillNumber == candidate, cancellationToken));

        return candidate;
    }

    public async Task<PurchaseDto?> UpdatePaymentDateAsync(
        Guid id,
        UpdatePurchasePaymentDateDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!dto.PaymentDateUtc.HasValue)
            throw new InvalidOperationException("Payment date is required.");

        var entity = await _purchases.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        entity.PaymentDateUtc = NormalizeUtc(dto.PaymentDateUtc.Value);
        _purchases.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
}
