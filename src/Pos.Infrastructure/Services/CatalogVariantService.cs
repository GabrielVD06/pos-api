using Microsoft.EntityFrameworkCore;
using Pos.Application.Common.Interfaces;
using Pos.Application.Features.Catalog.Variants;
using Pos.Domain.Entities;
using Pos.Domain.Enums;
using Pos.Infrastructure.Persistence;

namespace Pos.Infrastructure.Services;

public sealed class CatalogVariantService : ICatalogVariantService
{
    private const string NameSeparator = " · ";
    private const string LabelSeparator = " / ";
    private const int MaxVariantsPerGeneration = 400;

    private readonly ApplicationDbContext _db;

    public CatalogVariantService(ApplicationDbContext db) => _db = db;

    // ── Attributes ──────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<CatalogAttributeDto>> ListAttributesAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var attributes = await _db.CatalogAttributes.AsNoTracking()
            .Where(a => includeInactive || a.IsActive)
            .Include(a => a.Values)
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Name)
            .ToListAsync(cancellationToken);

        var usage = await _db.ProductTypeAttributes.AsNoTracking()
            .Where(pta => pta.ProductType.IsActive)
            .Select(pta => new { pta.CatalogAttributeId, pta.ProductType.Name })
            .ToListAsync(cancellationToken);
        var usageByAttribute = usage
            .GroupBy(u => u.CatalogAttributeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.Name).OrderBy(n => n).ToList());

        return attributes
            .Select(a => MapAttribute(a, usageByAttribute.GetValueOrDefault(a.Id) ?? []))
            .ToList();
    }

    public async Task<CatalogAttributeDto> CreateAttributeAsync(
        SaveCatalogAttributeDto dto,
        CancellationToken cancellationToken = default)
    {
        var name = RequireText(dto.Name, 80, "El nombre del atributo es obligatorio.");
        await EnsureAttributeNameAvailableAsync(name, excludeId: null, cancellationToken);

        var nextOrder = await _db.CatalogAttributes.Select(a => (int?)a.SortOrder).MaxAsync(cancellationToken) ?? -1;
        var entity = new CatalogAttribute
        {
            Id = Guid.NewGuid(),
            Name = name,
            SortOrder = nextOrder + 1,
            IsActive = true,
        };
        _db.CatalogAttributes.Add(entity);
        ApplyValues(entity, dto.Values, existing: [], usedValueIds: []);

        await _db.SaveChangesAsync(cancellationToken);
        return await GetAttributeDtoAsync(entity.Id, cancellationToken);
    }

    public async Task<CatalogAttributeDto?> UpdateAttributeAsync(
        Guid id,
        SaveCatalogAttributeDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.CatalogAttributes
            .Include(a => a.Values)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (entity is null)
            return null;

        var name = RequireText(dto.Name, 80, "El nombre del atributo es obligatorio.");
        await EnsureAttributeNameAvailableAsync(name, excludeId: id, cancellationToken);

        var valueIds = entity.Values.Select(v => v.Id).ToList();
        var usedValueIds = (await _db.ProductAttributeValues.AsNoTracking()
                .Where(pav => pav.CatalogAttributeValueId != null && valueIds.Contains(pav.CatalogAttributeValueId.Value))
                .Select(pav => pav.CatalogAttributeValueId!.Value)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();

        entity.Name = name;
        entity.IsActive = dto.IsActive;
        ApplyValues(entity, dto.Values, entity.Values.ToList(), usedValueIds);

        await _db.SaveChangesAsync(cancellationToken);
        await RefreshVariantLabelsForAttributeAsync(id, cancellationToken);
        return await GetAttributeDtoAsync(id, cancellationToken);
    }

    public async Task<bool> DeactivateAttributeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.CatalogAttributes.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (entity is null || !entity.IsActive)
            return false;

        entity.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private void ApplyValues(
        CatalogAttribute attribute,
        IReadOnlyList<SaveCatalogAttributeValueDto> posted,
        List<CatalogAttributeValue> existing,
        HashSet<Guid> usedValueIds)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var keptIds = new HashSet<Guid>();
        var order = 0;

        foreach (var item in posted)
        {
            var value = NormalizeOptional(item.Value, 80);
            if (value is null)
                continue;
            if (!seen.Add(value))
                throw new InvalidOperationException($"El valor \"{value}\" está repetido en {attribute.Name}.");

            var colorHex = NormalizeColorHex(item.ColorHex);
            var current = item.Id is { } valueId ? existing.FirstOrDefault(v => v.Id == valueId) : null;
            if (current is null)
            {
                var created = new CatalogAttributeValue
                {
                    Id = Guid.NewGuid(),
                    TenantId = attribute.TenantId,
                    CatalogAttributeId = attribute.Id,
                    Value = value,
                    ColorHex = colorHex,
                    SortOrder = order++,
                    IsActive = item.IsActive,
                };
                _db.CatalogAttributeValues.Add(created);
                continue;
            }

            keptIds.Add(current.Id);
            current.Value = value;
            current.ColorHex = colorHex;
            current.SortOrder = order++;
            current.IsActive = item.IsActive;
        }

        foreach (var removed in existing.Where(v => !keptIds.Contains(v.Id)))
        {
            if (usedValueIds.Contains(removed.Id))
            {
                // In use by variants: keep the row so history and stock stay valid.
                removed.IsActive = false;
                removed.SortOrder = order++;
            }
            else
            {
                _db.CatalogAttributeValues.Remove(removed);
            }
        }
    }

    private async Task<CatalogAttributeDto> GetAttributeDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var all = await ListAttributesAsync(includeInactive: true, cancellationToken);
        return all.First(a => a.Id == id);
    }

    private async Task EnsureAttributeNameAvailableAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        var lower = name.ToLower();
        var taken = await _db.CatalogAttributes.AnyAsync(
            a => a.Name.ToLower() == lower && (excludeId == null || a.Id != excludeId),
            cancellationToken);
        if (taken)
            throw new InvalidOperationException($"Ya existe un atributo llamado \"{name}\".");
    }

    // ── Category attributes ─────────────────────────────────────────────────

    public async Task<IReadOnlyList<ProductTypeAttributeDto>> GetProductTypeAttributesAsync(
        Guid productTypeId,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.ProductTypeAttributes.AsNoTracking()
            .Where(pta => pta.ProductTypeId == productTypeId && pta.CatalogAttribute.IsActive)
            .Include(pta => pta.CatalogAttribute)
            .ThenInclude(a => a.Values)
            .ToListAsync(cancellationToken);

        return rows
            .OrderByDescending(r => r.IsVariant)
            .ThenBy(r => r.SortOrder)
            .Select(r => new ProductTypeAttributeDto
            {
                CatalogAttributeId = r.CatalogAttributeId,
                Name = r.CatalogAttribute.Name,
                IsVariant = r.IsVariant,
                SortOrder = r.SortOrder,
                Values = r.CatalogAttribute.Values
                    .OrderBy(v => v.SortOrder)
                    .Select(MapValue)
                    .ToList(),
            })
            .ToList();
    }

    public async Task<IReadOnlyList<ProductTypeAttributeDto>?> SetProductTypeAttributesAsync(
        Guid productTypeId,
        IReadOnlyList<SetProductTypeAttributeDto> items,
        CancellationToken cancellationToken = default)
    {
        if (!await _db.ProductTypes.AnyAsync(t => t.Id == productTypeId, cancellationToken))
            return null;

        var attributeIds = items.Select(i => i.CatalogAttributeId).ToList();
        if (attributeIds.Distinct().Count() != attributeIds.Count)
            throw new InvalidOperationException("Un atributo no puede repetirse en la misma categoría.");

        var attributes = await _db.CatalogAttributes
            .Where(a => attributeIds.Contains(a.Id))
            .Include(a => a.Values)
            .ToListAsync(cancellationToken);
        if (attributes.Count != attributeIds.Count)
            throw new InvalidOperationException("Uno de los atributos no existe.");

        foreach (var item in items.Where(i => i.IsVariant))
        {
            var attribute = attributes.First(a => a.Id == item.CatalogAttributeId);
            if (!attribute.Values.Any(v => v.IsActive))
                throw new InvalidOperationException(
                    $"\"{attribute.Name}\" necesita valores (lista fija) para usarse como variante.");
        }

        var existing = await _db.ProductTypeAttributes
            .Where(pta => pta.ProductTypeId == productTypeId)
            .ToListAsync(cancellationToken);
        _db.ProductTypeAttributes.RemoveRange(existing.Where(e => !attributeIds.Contains(e.CatalogAttributeId)));

        var variantOrder = 0;
        var specOrder = 0;
        foreach (var item in items)
        {
            var row = existing.FirstOrDefault(e => e.CatalogAttributeId == item.CatalogAttributeId);
            if (row is null)
            {
                row = new ProductTypeAttribute
                {
                    Id = Guid.NewGuid(),
                    ProductTypeId = productTypeId,
                    CatalogAttributeId = item.CatalogAttributeId,
                };
                _db.ProductTypeAttributes.Add(row);
            }

            row.IsVariant = item.IsVariant;
            row.SortOrder = item.IsVariant ? variantOrder++ : specOrder++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await GetProductTypeAttributesAsync(productTypeId, cancellationToken);
    }

    // ── Models ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ProductModelListItemDto>> ListModelsAsync(
        string? search,
        Guid? productTypeId,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ProductModels.AsNoTracking()
            .Where(m => includeInactive || m.IsActive);
        if (productTypeId is { } typeId)
            query = query.Where(m => m.ProductTypeId == typeId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(m =>
                EF.Functions.ILike(m.Name, term)
                || (m.Brand != null && EF.Functions.ILike(m.Brand, term))
                || m.Variants.Any(v => v.Barcode != null && EF.Functions.ILike(v.Barcode, term)));
        }

        return await query
            .OrderBy(m => m.Name)
            .Select(m => new ProductModelListItemDto
            {
                Id = m.Id,
                Name = m.Name,
                Brand = m.Brand,
                ProductTypeId = m.ProductTypeId,
                ProductTypeName = m.ProductType.Name,
                BasePrice = m.BasePrice,
                TaxPercent = m.TaxPercent,
                IsActive = m.IsActive,
                VariantCount = m.Variants.Count(v => v.IsActive),
                OutOfStockCount = m.Variants.Count(v => v.IsActive && v.StockQuantity <= 0),
                WithoutBarcodeCount = m.Variants.Count(v => v.IsActive && v.Barcode == null),
                TotalStock = m.Variants.Where(v => v.IsActive).Sum(v => v.StockQuantity),
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductModelDetailDto?> GetModelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var model = await _db.ProductModels.AsNoTracking()
            .Include(m => m.ProductType)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (model is null)
            return null;

        var axes = (await GetProductTypeAttributesAsync(model.ProductTypeId, cancellationToken))
            .Where(a => a.IsVariant)
            .ToList();

        var variants = await _db.Products.AsNoTracking()
            .Where(p => p.ProductModelId == id)
            .Include(p => p.AttributeValues)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return new ProductModelDetailDto
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            Brand = model.Brand,
            UnitOfMeasure = model.UnitOfMeasure,
            ProductTypeId = model.ProductTypeId,
            ProductTypeName = model.ProductType.Name,
            BasePrice = model.BasePrice,
            TaxPercent = model.TaxPercent,
            IsActive = model.IsActive,
            VariantAttributes = axes,
            Variants = variants.Select(MapVariant).ToList(),
        };
    }

    public async Task<ProductModelDetailDto> CreateModelAsync(
        SaveProductModelDto dto,
        CancellationToken cancellationToken = default)
    {
        await EnsureProductTypeActiveAsync(dto.ProductTypeId, cancellationToken);
        var name = RequireText(dto.Name, 200, "El nombre del modelo es obligatorio.");
        await EnsureModelNameAvailableAsync(name, excludeId: null, cancellationToken);

        var model = new ProductModel
        {
            Id = Guid.NewGuid(),
            ProductTypeId = dto.ProductTypeId,
            Name = name,
            Description = NormalizeOptional(dto.Description, 2000),
            Brand = NormalizeOptional(dto.Brand, 120),
            UnitOfMeasure = NormalizeOptional(dto.UnitOfMeasure, 20) ?? "und",
            BasePrice = dto.BasePrice,
            TaxPercent = dto.TaxPercent,
            IsActive = true,
        };
        _db.ProductModels.Add(model);
        await _db.SaveChangesAsync(cancellationToken);
        return (await GetModelAsync(model.Id, cancellationToken))!;
    }

    public async Task<ProductModelDetailDto?> UpdateModelAsync(
        Guid id,
        SaveProductModelDto dto,
        CancellationToken cancellationToken = default)
    {
        var model = await _db.ProductModels.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (model is null)
            return null;

        await EnsureProductTypeActiveAsync(dto.ProductTypeId, cancellationToken);
        var name = RequireText(dto.Name, 200, "El nombre del modelo es obligatorio.");
        await EnsureModelNameAvailableAsync(name, excludeId: id, cancellationToken);

        var variants = await _db.Products
            .Where(p => p.ProductModelId == id)
            .ToListAsync(cancellationToken);

        if (dto.ProductTypeId != model.ProductTypeId && variants.Count > 0)
            throw new InvalidOperationException(
                "No se puede cambiar la categoría de un modelo que ya tiene variantes: sus atributos dependen de la categoría.");

        model.ProductTypeId = dto.ProductTypeId;
        model.Name = name;
        model.Description = NormalizeOptional(dto.Description, 2000);
        model.Brand = NormalizeOptional(dto.Brand, 120);
        model.UnitOfMeasure = NormalizeOptional(dto.UnitOfMeasure, 20) ?? "und";
        model.BasePrice = dto.BasePrice;
        model.TaxPercent = dto.TaxPercent;
        model.IsActive = dto.IsActive;

        foreach (var variant in variants)
        {
            ApplyModelToVariant(model, variant);
            if (!model.IsActive)
                variant.IsActive = false;
        }

        await EnsureVariantNamesAvailableAsync(variants, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return await GetModelAsync(id, cancellationToken);
    }

    public async Task<bool> DeactivateModelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var model = await _db.ProductModels.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (model is null || !model.IsActive)
            return false;

        model.IsActive = false;
        var variants = await _db.Products.Where(p => p.ProductModelId == id && p.IsActive).ToListAsync(cancellationToken);
        foreach (var variant in variants)
            variant.IsActive = false;

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<GenerateVariantsResultDto?> GenerateVariantsAsync(
        Guid modelId,
        GenerateVariantsDto dto,
        CancellationToken cancellationToken = default)
    {
        var model = await _db.ProductModels.FirstOrDefaultAsync(m => m.Id == modelId, cancellationToken);
        if (model is null)
            return null;
        if (!model.IsActive)
            throw new InvalidOperationException("Active el modelo antes de generar variantes.");

        var axes = (await GetProductTypeAttributesAsync(model.ProductTypeId, cancellationToken))
            .Where(a => a.IsVariant)
            .ToList();
        if (axes.Count == 0)
            throw new InvalidOperationException(
                "La categoría no tiene atributos de variante. Asígnelos en Categorías (por ejemplo Color y Talla).");

        var lists = new List<List<CatalogAttributeValueDto>>();
        foreach (var axis in axes)
        {
            var selected = dto.Selections.FirstOrDefault(s => s.CatalogAttributeId == axis.CatalogAttributeId)?.ValueIds ?? [];
            var values = axis.Values.Where(v => v.IsActive && selected.Contains(v.Id)).ToList();
            if (values.Count == 0)
                throw new InvalidOperationException($"Elija al menos un valor de {axis.Name}.");
            lists.Add(values);
        }

        var combinations = lists.Aggregate(
            (IEnumerable<List<CatalogAttributeValueDto>>)[[]],
            (acc, values) => acc.SelectMany(prefix => values.Select(v => new List<CatalogAttributeValueDto>(prefix) { v })))
            .ToList();
        if (combinations.Count > MaxVariantsPerGeneration)
            throw new InvalidOperationException(
                $"Son {combinations.Count} combinaciones; el máximo por vez es {MaxVariantsPerGeneration}.");

        var existingKeys = (await _db.Products.AsNoTracking()
                .Where(p => p.ProductModelId == modelId)
                .Include(p => p.AttributeValues)
                .ToListAsync(cancellationToken))
            .Select(p => CombinationKey(axes, p.AttributeValues))
            .ToHashSet();

        var created = new List<Product>();
        var skipped = 0;
        foreach (var combination in combinations)
        {
            var key = string.Join("|", combination.Select(v => v.Id));
            if (!existingKeys.Add(key))
            {
                skipped++;
                continue;
            }

            var variant = new Product
            {
                Id = Guid.NewGuid(),
                CompositionType = EProductType.Resale,
                ProductModelId = model.Id,
                UsesModelPrice = true,
                VariantLabel = string.Join(LabelSeparator, combination.Select(v => v.Value)),
                IsActive = true,
            };
            ApplyModelToVariant(model, variant);
            for (var i = 0; i < axes.Count; i++)
            {
                variant.AttributeValues.Add(new ProductAttributeValue
                {
                    Id = Guid.NewGuid(),
                    ProductId = variant.Id,
                    CatalogAttributeId = axes[i].CatalogAttributeId,
                    CatalogAttributeValueId = combination[i].Id,
                });
            }

            created.Add(variant);
        }

        await EnsureVariantNamesAvailableAsync(created, cancellationToken);
        _db.Products.AddRange(created);
        await _db.SaveChangesAsync(cancellationToken);

        return new GenerateVariantsResultDto
        {
            Created = created.Count,
            Skipped = skipped,
            Model = (await GetModelAsync(modelId, cancellationToken))!,
        };
    }

    public async Task<ProductVariantDto?> UpdateVariantAsync(
        Guid modelId,
        Guid productId,
        UpdateProductVariantDto dto,
        CancellationToken cancellationToken = default)
    {
        var model = await _db.ProductModels.AsNoTracking().FirstOrDefaultAsync(m => m.Id == modelId, cancellationToken);
        var variant = await _db.Products
            .Include(p => p.AttributeValues)
            .FirstOrDefaultAsync(p => p.Id == productId && p.ProductModelId == modelId, cancellationToken);
        if (model is null || variant is null)
            return null;

        var barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? null : dto.Barcode.Trim().ToUpperInvariant();
        if (barcode is not null && await _db.Products.AnyAsync(p => p.Id != productId && p.Barcode == barcode, cancellationToken))
            throw new InvalidOperationException($"El código {barcode} ya está asignado a otro producto.");

        var sku = NormalizeOptional(dto.Sku, 64);
        if (sku is not null && await _db.Products.AnyAsync(p => p.Id != productId && p.Sku == sku, cancellationToken))
            throw new InvalidOperationException($"El SKU {sku} ya está asignado a otro producto.");

        variant.Barcode = barcode;
        variant.Sku = sku;
        variant.UsesModelPrice = dto.OwnPrice is null;
        variant.UnitPrice = dto.OwnPrice ?? model.BasePrice;
        variant.StockQuantity = dto.StockQuantity;
        variant.MinStockQuantity = dto.MinStockQuantity;
        variant.IsActive = dto.IsActive && model.IsActive;

        await _db.SaveChangesAsync(cancellationToken);
        return MapVariant(variant);
    }

    private static void ApplyModelToVariant(ProductModel model, Product variant)
    {
        variant.ProductTypeId = model.ProductTypeId;
        variant.Name = string.IsNullOrWhiteSpace(variant.VariantLabel)
            ? model.Name
            : Truncate($"{model.Name}{NameSeparator}{variant.VariantLabel}", 200);
        variant.Description = model.Description;
        variant.Brand = model.Brand;
        variant.UnitOfMeasure = model.UnitOfMeasure;
        variant.TaxPercent = model.TaxPercent;
        if (variant.UsesModelPrice)
            variant.UnitPrice = model.BasePrice;
    }

    private async Task RefreshVariantLabelsForAttributeAsync(Guid attributeId, CancellationToken cancellationToken)
    {
        var variantIds = await _db.ProductAttributeValues.AsNoTracking()
            .Where(pav => pav.CatalogAttributeId == attributeId && pav.CatalogAttributeValueId != null)
            .Select(pav => pav.ProductId)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (variantIds.Count == 0)
            return;

        var variants = await _db.Products
            .Where(p => variantIds.Contains(p.Id) && p.ProductModelId != null)
            .Include(p => p.ProductModel)
            .Include(p => p.AttributeValues)
            .ThenInclude(pav => pav.CatalogAttributeValue)
            .ToListAsync(cancellationToken);

        var axesByType = new Dictionary<Guid, List<ProductTypeAttributeDto>>();
        foreach (var variant in variants)
        {
            if (!axesByType.TryGetValue(variant.ProductTypeId, out var axes))
            {
                axes = (await GetProductTypeAttributesAsync(variant.ProductTypeId, cancellationToken))
                    .Where(a => a.IsVariant)
                    .ToList();
                axesByType[variant.ProductTypeId] = axes;
            }

            var labels = axes
                .Select(axis => variant.AttributeValues
                    .FirstOrDefault(pav => pav.CatalogAttributeId == axis.CatalogAttributeId)?
                    .CatalogAttributeValue?.Value)
                .Where(v => v is not null)
                .ToList();
            variant.VariantLabel = labels.Count == 0 ? variant.VariantLabel : string.Join(LabelSeparator, labels);
            ApplyModelToVariant(variant.ProductModel!, variant);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureVariantNamesAvailableAsync(IReadOnlyList<Product> variants, CancellationToken cancellationToken)
    {
        if (variants.Count == 0)
            return;

        var ids = variants.Select(v => v.Id).ToList();
        var names = variants.Where(v => v.IsActive).Select(v => v.Name).ToList();
        var clash = await _db.Products
            .Where(p => p.IsActive && !ids.Contains(p.Id) && names.Contains(p.Name))
            .Select(p => p.Name)
            .FirstOrDefaultAsync(cancellationToken);
        if (clash is not null)
            throw new InvalidOperationException($"Ya existe un producto activo llamado \"{clash}\".");
    }

    private async Task EnsureModelNameAvailableAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        var lower = name.ToLower();
        var taken = await _db.ProductModels.AnyAsync(
            m => m.IsActive && m.Name.ToLower() == lower && (excludeId == null || m.Id != excludeId),
            cancellationToken);
        if (taken)
            throw new InvalidOperationException($"Ya existe un modelo activo llamado \"{name}\".");
    }

    private async Task EnsureProductTypeActiveAsync(Guid productTypeId, CancellationToken cancellationToken)
    {
        if (!await _db.ProductTypes.AnyAsync(t => t.Id == productTypeId && t.IsActive, cancellationToken))
            throw new InvalidOperationException("La categoría no existe o está inactiva.");
    }

    private static string CombinationKey(
        IReadOnlyList<ProductTypeAttributeDto> axes,
        IEnumerable<ProductAttributeValue> values)
    {
        var byAttribute = values.ToDictionary(v => v.CatalogAttributeId, v => v.CatalogAttributeValueId);
        return string.Join("|", axes.Select(a => byAttribute.GetValueOrDefault(a.CatalogAttributeId)?.ToString() ?? "-"));
    }

    // ── Specifications ──────────────────────────────────────────────────────

    public async Task<ProductSpecificationsDto?> GetSpecificationsAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.ProductModel)
            .Include(p => p.AttributeValues)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
            return null;

        var specs = (await GetProductTypeAttributesAsync(product.ProductTypeId, cancellationToken))
            .Where(a => !a.IsVariant)
            .ToList();

        return new ProductSpecificationsDto
        {
            ProductId = product.Id,
            ProductModelId = product.ProductModelId,
            ProductModelName = product.ProductModel?.Name,
            VariantLabel = product.VariantLabel,
            Specifications = specs
                .Select(s => new ProductSpecificationDto
                {
                    CatalogAttributeId = s.CatalogAttributeId,
                    Name = s.Name,
                    Value = product.AttributeValues
                        .FirstOrDefault(v => v.CatalogAttributeId == s.CatalogAttributeId)?.TextValue,
                    Suggestions = s.Values.Where(v => v.IsActive).Select(v => v.Value).ToList(),
                })
                .ToList(),
        };
    }

    public async Task<ProductSpecificationsDto?> SetSpecificationsAsync(
        Guid productId,
        IReadOnlyList<SetProductSpecificationDto> items,
        CancellationToken cancellationToken = default)
    {
        var product = await _db.Products
            .Include(p => p.AttributeValues)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
            return null;

        var specIds = (await GetProductTypeAttributesAsync(product.ProductTypeId, cancellationToken))
            .Where(a => !a.IsVariant)
            .Select(a => a.CatalogAttributeId)
            .ToHashSet();

        foreach (var item in items)
        {
            if (!specIds.Contains(item.CatalogAttributeId))
                continue;

            var value = NormalizeOptional(item.Value, 200);
            var row = product.AttributeValues.FirstOrDefault(v => v.CatalogAttributeId == item.CatalogAttributeId);
            if (value is null)
            {
                if (row is not null && row.CatalogAttributeValueId is null)
                    _db.ProductAttributeValues.Remove(row);
                continue;
            }

            if (row is null)
            {
                _db.ProductAttributeValues.Add(new ProductAttributeValue
                {
                    Id = Guid.NewGuid(),
                    ProductId = productId,
                    CatalogAttributeId = item.CatalogAttributeId,
                    TextValue = value,
                });
            }
            else if (row.CatalogAttributeValueId is null)
            {
                row.TextValue = value;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await GetSpecificationsAsync(productId, cancellationToken);
    }

    // ── Mapping / helpers ───────────────────────────────────────────────────

    private static CatalogAttributeDto MapAttribute(CatalogAttribute a, IReadOnlyList<string> productTypeNames) => new()
    {
        Id = a.Id,
        Name = a.Name,
        SortOrder = a.SortOrder,
        IsActive = a.IsActive,
        Values = a.Values.OrderBy(v => v.SortOrder).Select(MapValue).ToList(),
        ProductTypeNames = productTypeNames,
    };

    private static CatalogAttributeValueDto MapValue(CatalogAttributeValue v) => new()
    {
        Id = v.Id,
        Value = v.Value,
        ColorHex = v.ColorHex,
        SortOrder = v.SortOrder,
        IsActive = v.IsActive,
    };

    private static ProductVariantDto MapVariant(Product p) => new()
    {
        ProductId = p.Id,
        Name = p.Name,
        VariantLabel = p.VariantLabel,
        Barcode = p.Barcode,
        Sku = p.Sku,
        UsesModelPrice = p.UsesModelPrice,
        UnitPrice = p.UnitPrice,
        StockQuantity = p.StockQuantity,
        MinStockQuantity = p.MinStockQuantity,
        IsActive = p.IsActive,
        ValueIds = p.AttributeValues
            .Where(v => v.CatalogAttributeValueId != null)
            .GroupBy(v => v.CatalogAttributeId)
            .ToDictionary(g => g.Key, g => g.First().CatalogAttributeValueId!.Value),
    };

    private static string RequireText(string? value, int maxLength, string message) =>
        NormalizeOptional(value, maxLength) ?? throw new InvalidOperationException(message);

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private static string? NormalizeColorHex(string? value)
    {
        var hex = NormalizeOptional(value, 9);
        if (hex is null)
            return null;
        if (!hex.StartsWith('#'))
            hex = "#" + hex;
        return System.Text.RegularExpressions.Regex.IsMatch(hex, "^#[0-9a-fA-F]{6}$") ? hex.ToUpperInvariant() : null;
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
