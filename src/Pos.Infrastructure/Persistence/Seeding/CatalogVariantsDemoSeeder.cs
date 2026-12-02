using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pos.Domain.Entities;
using Pos.Domain.Enums;

namespace Pos.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo attribute templates per business type (ropa, calzado, tornillería, ferretería, farmacia)
/// plus sample models with variants. Idempotent: skips tenants that already have attributes.
/// Runs with no current tenant, so every row sets TenantId explicitly.
/// </summary>
public static class CatalogVariantsDemoSeeder
{
    private sealed record AttributeTemplate(string Name, (string Value, string? Hex)[] Values);

    private sealed record ModelTemplate(
        string ProductTypeName,
        string Name,
        string Brand,
        decimal BasePrice,
        string BarcodePrefix,
        (string Attribute, string[] Values)[] Axes,
        Dictionary<string, decimal>? OwnPrices = null,
        string Unit = "und");

    private static readonly (string, string?)[] Colors =
    [
        ("Blanco", "#FFFFFF"), ("Negro", "#111111"), ("Azul", "#1E40AF"), ("Gris", "#6B7280"),
        ("Beige", "#D6C7A1"), ("Rojo", "#B91C1C"), ("Verde", "#15803D"), ("Café", "#6B4226"),
    ];

    private static readonly AttributeTemplate Color = new("Color", Colors);
    private static readonly AttributeTemplate Size = new("Talla", Values("XS", "S", "M", "L", "XL", "XXL"));
    private static readonly AttributeTemplate JeanSize = new("Talla jean", Values("28", "30", "32", "34", "36", "38"));
    private static readonly AttributeTemplate ShoeSize = new("Talla calzado", Values("35", "36", "37", "38", "39", "40", "41", "42", "43", "44"));
    private static readonly AttributeTemplate Measure = new("Medida", Values("6 x 1\"", "6 x 1-1/4\"", "8 x 1-1/2\"", "8 x 2\"", "10 x 2-1/2\""));
    private static readonly AttributeTemplate Material = new("Material", Values("Acero negro", "Galvanizado", "Inoxidable", "Bronce"));
    private static readonly AttributeTemplate Head = new("Tipo de cabeza", Values("Phillips", "Hexagonal", "Plana"));
    private static readonly AttributeTemplate Voltage = new("Voltaje", Values("110 V", "220 V", "12 V", "20 V"));
    private static readonly AttributeTemplate Power = new("Potencia", Values("9 W", "650 W", "800 W"));
    private static readonly AttributeTemplate Warranty = new("Garantía", Values("3 meses", "6 meses", "12 meses"));
    private static readonly AttributeTemplate Presentation = new("Presentación", Values("Tabletas", "Cápsulas", "Jarabe", "Crema", "Sobres"));
    private static readonly AttributeTemplate Strength = new("Concentración", Values("250 mg", "500 mg", "1 g"));

    public static async Task SeedAsync(ApplicationDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        await SeedTenantAsync(
            db,
            DevelopmentSeedIds.TenantId,
            extraProductTypes: ["Tornillería"],
            attributes: [Color, Size, ShoeSize, Measure, Material, Head, Voltage, Power, Warranty],
            assignments: new()
            {
                ["Ropa"] = [("Color", true), ("Talla", true)],
                ["Calzado"] = [("Color", true), ("Talla calzado", true)],
                ["Tornillería"] = [("Medida", true), ("Material", true), ("Tipo de cabeza", true)],
                ["Ferretería"] = [("Voltaje", false), ("Potencia", false), ("Garantía", false)],
                ["Electrónica"] = [("Voltaje", false), ("Potencia", false), ("Garantía", false)],
                ["Hogar"] = [("Voltaje", false), ("Potencia", false), ("Garantía", false)],
            },
            models:
            [
                new("Ropa", "Camisa Oxford manga larga", "Oxford Co", 79000m, "770200",
                    [("Color", ["Azul", "Blanco", "Negro"]), ("Talla", ["S", "M", "L", "XL"])],
                    new() { ["Azul / XL"] = 85000m, ["Blanco / XL"] = 85000m, ["Negro / XL"] = 85000m }),
                new("Tornillería", "Tornillo drywall", "Fijamax", 150m, "770201",
                    [("Medida", ["6 x 1\"", "6 x 1-1/4\"", "8 x 1-1/2\"", "8 x 2\""]), ("Material", ["Acero negro", "Galvanizado"]), ("Tipo de cabeza", ["Phillips", "Hexagonal"])]),
            ],
            specs: new()
            {
                ["Martillo de uña 16 oz"] = [("Garantía", "6 meses")],
                ["Bombillo LED 9W"] = [("Voltaje", "110 V"), ("Potencia", "9 W"), ("Garantía", "12 meses")],
                ["Cable USB"] = [("Garantía", "3 meses")],
            },
            logger,
            cancellationToken);

        await SeedTenantAsync(
            db,
            RetailExtraSeedIds.Clothing.TenantId,
            extraProductTypes: [],
            attributes: [Color, Size, JeanSize, ShoeSize],
            assignments: new()
            {
                ["Camisetas"] = [("Color", true), ("Talla", true)],
                ["Pantalones"] = [("Color", true), ("Talla jean", true)],
                ["Vestidos"] = [("Color", true), ("Talla", true)],
                ["Abrigos"] = [("Color", true), ("Talla", true)],
                ["Calzado"] = [("Color", true), ("Talla calzado", true)],
            },
            models:
            [
                new("Camisetas", "Camiseta básica algodón", "Urban", 39000m, "770500",
                    [("Color", ["Blanco", "Negro", "Gris"]), ("Talla", ["XS", "S", "M", "L", "XL"])]),
                new("Pantalones", "Jean slim", "Denim Co", 119000m, "770501",
                    [("Color", ["Azul", "Negro"]), ("Talla jean", ["28", "30", "32", "34", "36"])]),
            ],
            specs: new(),
            logger,
            cancellationToken);

        await SeedTenantAsync(
            db,
            RetailExtraSeedIds.Pharmacy.TenantId,
            extraProductTypes: [],
            attributes: [Presentation, Strength],
            assignments: new()
            {
                ["Analgésicos"] = [("Presentación", false), ("Concentración", false)],
                ["Antibióticos"] = [("Presentación", false), ("Concentración", false)],
                ["Vitaminas"] = [("Presentación", false), ("Concentración", false)],
                ["OTC"] = [("Presentación", false)],
            },
            models: [],
            specs: new(),
            logger,
            cancellationToken);
    }

    private static async Task SeedTenantAsync(
        ApplicationDbContext db,
        Guid tenantId,
        string[] extraProductTypes,
        AttributeTemplate[] attributes,
        Dictionary<string, (string Attribute, bool IsVariant)[]> assignments,
        ModelTemplate[] models,
        Dictionary<string, (string Attribute, string Value)[]> specs,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (!await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Id == tenantId, cancellationToken))
            return;
        if (await db.CatalogAttributes.IgnoreQueryFilters().AnyAsync(a => a.TenantId == tenantId, cancellationToken))
            return;

        var types = await db.ProductTypes.IgnoreQueryFilters()
            .Where(t => t.TenantId == tenantId)
            .ToListAsync(cancellationToken);
        foreach (var name in extraProductTypes.Where(n => types.All(t => t.Name != n)))
        {
            var type = new ProductType
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = name,
                Description = $"Categoría: {name}",
                IsActive = true,
            };
            db.ProductTypes.Add(type);
            types.Add(type);
        }

        var attributeByName = new Dictionary<string, CatalogAttribute>();
        for (var i = 0; i < attributes.Length; i++)
        {
            var template = attributes[i];
            var attribute = new CatalogAttribute
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = template.Name,
                SortOrder = i,
                IsActive = true,
            };
            for (var v = 0; v < template.Values.Length; v++)
            {
                attribute.Values.Add(new CatalogAttributeValue
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    CatalogAttributeId = attribute.Id,
                    Value = template.Values[v].Value,
                    ColorHex = template.Values[v].Hex,
                    SortOrder = v,
                    IsActive = true,
                });
            }

            db.CatalogAttributes.Add(attribute);
            attributeByName[template.Name] = attribute;
        }

        foreach (var (typeName, items) in assignments)
        {
            var type = types.FirstOrDefault(t => t.Name == typeName);
            if (type is null)
                continue;

            var variantOrder = 0;
            var specOrder = 0;
            foreach (var (attributeName, isVariant) in items)
            {
                db.ProductTypeAttributes.Add(new ProductTypeAttribute
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductTypeId = type.Id,
                    CatalogAttributeId = attributeByName[attributeName].Id,
                    IsVariant = isVariant,
                    SortOrder = isVariant ? variantOrder++ : specOrder++,
                });
            }
        }

        foreach (var template in models)
        {
            var type = types.FirstOrDefault(t => t.Name == template.ProductTypeName);
            if (type is not null)
                AddModel(db, tenantId, type, template, attributeByName);
        }

        if (specs.Count > 0)
        {
            var names = specs.Keys.ToList();
            var products = await db.Products.IgnoreQueryFilters()
                .Where(p => p.TenantId == tenantId && names.Contains(p.Name))
                .ToListAsync(cancellationToken);
            foreach (var product in products)
            {
                foreach (var (attributeName, value) in specs[product.Name])
                {
                    db.ProductAttributeValues.Add(new ProductAttributeValue
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = product.Id,
                        CatalogAttributeId = attributeByName[attributeName].Id,
                        TextValue = value,
                    });
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded catalog attributes and variant models for tenant {TenantId}.", tenantId);
    }

    private static void AddModel(
        ApplicationDbContext db,
        Guid tenantId,
        ProductType type,
        ModelTemplate template,
        Dictionary<string, CatalogAttribute> attributeByName)
    {
        var model = new ProductModel
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductTypeId = type.Id,
            Name = template.Name,
            Brand = template.Brand,
            Description = $"Modelo de demostración — {template.Name}",
            UnitOfMeasure = template.Unit,
            BasePrice = template.BasePrice,
            TaxPercent = 19m,
            IsActive = true,
        };
        db.ProductModels.Add(model);

        IEnumerable<List<CatalogAttributeValue>> combinations = [[]];
        foreach (var (attributeName, valueNames) in template.Axes)
        {
            var values = attributeByName[attributeName].Values
                .Where(v => valueNames.Contains(v.Value))
                .OrderBy(v => v.SortOrder)
                .ToList();
            combinations = combinations.SelectMany(prefix => values.Select(v => new List<CatalogAttributeValue>(prefix) { v })).ToList();
        }

        var index = 0;
        foreach (var combination in combinations)
        {
            index++;
            var label = string.Join(" / ", combination.Select(v => v.Value));
            decimal? ownPrice = template.OwnPrices is not null && template.OwnPrices.TryGetValue(label, out var price)
                ? price
                : null;
            // Deterministic demo stock with a few sold-out cells to show in the matrix.
            var stock = index % 5 == 0 ? 0m : (index * 7 % 11) + 1;
            var variant = new Product
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductTypeId = type.Id,
                ProductModelId = model.Id,
                CompositionType = EProductType.Resale,
                Name = $"{template.Name} · {label}",
                VariantLabel = label,
                Description = model.Description,
                Brand = template.Brand,
                UnitOfMeasure = template.Unit,
                TaxPercent = 19m,
                UsesModelPrice = ownPrice is null,
                UnitPrice = ownPrice ?? template.BasePrice,
                ManualCostPrice = Math.Round((ownPrice ?? template.BasePrice) * 0.5m, 0),
                StockQuantity = template.Unit == "und" && template.BasePrice < 1000m ? stock * 100 : stock,
                MinStockQuantity = template.BasePrice < 1000m ? 100m : 2m,
                Barcode = Ean13(template.BarcodePrefix, index),
                IsActive = true,
            };
            foreach (var value in combination)
            {
                variant.AttributeValues.Add(new ProductAttributeValue
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = variant.Id,
                    CatalogAttributeId = value.CatalogAttributeId,
                    CatalogAttributeValueId = value.Id,
                });
            }

            db.Products.Add(variant);
        }
    }

    private static (string, string?)[] Values(params string[] values) =>
        values.Select(v => (v, (string?)null)).ToArray();

    /// <summary>12-digit body (prefix + sequence) plus a valid EAN-13 check digit.</summary>
    private static string Ean13(string prefix, int sequence)
    {
        var body = prefix + sequence.ToString().PadLeft(12 - prefix.Length, '0');
        var sum = 0;
        for (var i = 0; i < 12; i++)
            sum += (body[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return body + ((10 - sum % 10) % 10);
    }
}
