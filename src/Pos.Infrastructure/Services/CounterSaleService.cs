using System.Text;
using Microsoft.EntityFrameworkCore;
using Pos.Application.Common;
using Pos.Application.Common.Interfaces;
using Pos.Application.Features.Sales.Bills;
using Pos.Application.Features.Sales.Counter;
using Pos.Application.Features.Sales.SalesReceipts;
using Pos.Domain.Entities;
using Pos.Domain.Enums;
using Pos.Infrastructure.Common;
using Pos.Infrastructure.Persistence;
using Pos.Infrastructure.SalesReceipts;

namespace Pos.Infrastructure.Services;

public sealed class CounterSaleService : ICounterSaleService
{
    private readonly ApplicationDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICashierShiftService _cashierShifts;
    private readonly ISalesReceiptService _salesReceipts;
    private readonly IPrintJobQueue? _printJobs;

    public CounterSaleService(
        ApplicationDbContext db,
        IUnitOfWork unitOfWork,
        ICashierShiftService cashierShifts,
        ISalesReceiptService salesReceipts,
        IPrintJobQueue? printJobs = null)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _cashierShifts = cashierShifts;
        _salesReceipts = salesReceipts;
        _printJobs = printJobs;
    }

    public async Task<CounterSaleQuoteDto> QuoteAsync(CounterSaleDto dto, CancellationToken cancellationToken = default)
    {
        var priced = await PriceLinesAsync(dto, cancellationToken);
        return ToQuote(priced, dto.DiscountAmount ?? 0m);
    }

    public async Task<CounterSaleResultDto> CheckoutAsync(CounterSaleDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Payments.Count == 0)
            throw new InvalidOperationException("Agregue al menos un pago.");

        var priced = await PriceLinesAsync(dto, cancellationToken);
        var quote = ToQuote(priced, dto.DiscountAmount ?? 0m);
        var paymentSum = decimal.Round(dto.Payments.Sum(p => p.Amount), 2, MidpointRounding.AwayFromZero);
        if (paymentSum != quote.TotalDue)
            throw new InvalidOperationException(
                $"Los pagos ({paymentSum:N2}) deben coincidir con el total ({quote.TotalDue:N2}).");

        var mode = await StockControlHelper.GetModeAsync(_db, cancellationToken);
        if (mode == StockControlMode.ProductUnits)
        {
            foreach (var line in priced)
            {
                if (line.Product.StockQuantity < line.Quantity)
                    throw new InvalidOperationException(
                        $"No hay stock suficiente de {line.Product.Name}. Disponible: {line.Product.StockQuantity:0.####}.");
            }
        }

        var (shiftId, processedByUserId) = await _cashierShifts.RequireOpenShiftAsync(cancellationToken);
        var cashierName = await ResolveCashierNameAsync(processedByUserId, cancellationToken);
        var customer = await ResolveCustomerAsync(dto.CustomerId, cancellationToken);
        var settings = await GetOrCreateSettingsAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var orderId = Guid.NewGuid();
        var billId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var orderNumber = $"P-{ColombiaTime.NowStamp("yyyyMMdd")}-{Random.Shared.Next(1000, 9999)}";
        var billNumber = await GenerateBillNumberAsync(cancellationToken);
        var consecutive = await AllocateConsecutiveAsync(settings, cancellationToken);
        var invoiceNumber = BillCheckoutCalculator.FormatInvoiceDisplayNumber(settings.InvoiceNumberPrefix, consecutive);

        var order = new SalesOrder
        {
            Id = orderId,
            CustomerId = customer.Id,
            Number = orderNumber,
            OpenedAtUtc = now,
            ClosedAtUtc = now,
            Status = SalesOrderStatus.Paid,
            Subtotal = quote.Subtotal,
            TaxAmount = quote.TaxAmount,
            Total = quote.TotalDue,
        };
        await _db.SalesOrders.AddAsync(order, cancellationToken);

        var saleLines = new List<SalesOrderLine>();
        foreach (var line in priced)
        {
            var saleLine = new SalesOrderLine
            {
                Id = Guid.NewGuid(),
                SalesOrderId = orderId,
                ProductId = line.Product.Id,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineTotal = line.LineTotal,
                UnitCostPrice = line.Product.ManualCostPrice,
            };
            saleLines.Add(saleLine);
            await _db.SalesOrderLines.AddAsync(saleLine, cancellationToken);
        }

        var bill = new Bill
        {
            Id = billId,
            CustomerId = customer.Id,
            Number = billNumber,
            Status = BillStatus.Paid,
            Subtotal = quote.Subtotal,
            DiscountAmount = quote.DiscountAmount,
            TipAmount = 0,
            TaxAmount = quote.TaxAmount,
            Total = quote.TotalDue,
            IssuedAtUtc = now,
            PaidAtUtc = now,
            CashierShiftId = shiftId,
            ProcessedByUserId = processedByUserId,
            DianConsecutiveNumber = consecutive,
            ProcessedByDisplayName = cashierName,
            TableCodesSnapshot = "Mostrador",
            OrderNumbersSnapshot = orderNumber,
        };
        await _db.Bills.AddAsync(bill, cancellationToken);
        await _db.BillSalesOrders.AddAsync(new BillSalesOrder { BillId = billId, SalesOrderId = orderId }, cancellationToken);

        for (var i = 0; i < priced.Count; i++)
        {
            var line = priced[i];
            var saleLine = saleLines[i];
            await _db.BillLines.AddAsync(
                new BillLine
                {
                    Id = Guid.NewGuid(),
                    BillId = billId,
                    SalesOrderLineId = saleLine.Id,
                    ProductId = line.Product.Id,
                    ProductName = line.Product.Name,
                    ProductTypeName = line.Product.ProductType?.Name ?? "General",
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    LineTotal = line.LineTotal,
                    UnitCostPrice = line.Product.ManualCostPrice,
                    ImpoconsumoAmount = line.TaxAmount,
                },
                cancellationToken);
        }

        var invoice = new Invoice
        {
            Id = invoiceId,
            BillId = billId,
            SalesOrderId = orderId,
            CustomerId = customer.Id,
            Number = invoiceNumber,
            Status = InvoiceStatus.Paid,
            Subtotal = quote.Subtotal,
            TaxAmount = quote.TaxAmount,
            Total = quote.TotalDue,
            IssuedAtUtc = now,
        };
        await _db.Invoices.AddAsync(invoice, cancellationToken);

        foreach (var payment in dto.Payments)
        {
            await _db.Payments.AddAsync(
                new Payment
                {
                    Id = Guid.NewGuid(),
                    BillId = billId,
                    InvoiceId = invoiceId,
                    SalesOrderId = orderId,
                    Amount = payment.Amount,
                    Method = payment.Method,
                    Status = PaymentStatus.Completed,
                    ExternalReference = payment.ExternalReference?.Trim(),
                    PaidAtUtc = now,
                    CashierShiftId = shiftId,
                    ProcessedByUserId = processedByUserId,
                },
                cancellationToken);
        }

        if (mode != StockControlMode.None)
        {
            foreach (var line in priced)
            {
                line.Product.StockQuantity = InventoryCosting.SubtractStock(line.Product.StockQuantity, line.Quantity);
                _db.Products.Update(line.Product);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        string? pdf = null;
        string? xml = null;
        try
        {
            var receipt = await _salesReceipts.BuildModelAsync(bill, settings, cancellationToken);
            var rates = priced.Select(l => l.Product.TaxPercent).Distinct().ToList();
            if (rates.Count == 1)
                receipt.ImpoconsumoPercent = rates[0];
            var files = await _salesReceipts.GenerateFilesAsync(receipt, cancellationToken);
            pdf = files.PdfRelativePath;
            xml = files.XmlRelativePath;
            bill.ReceiptPdfRelativePath = pdf;
            bill.ReceiptXmlRelativePath = xml;
            _db.Bills.Update(bill);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            if (dto.PrintReceipt)
                await EnqueueReceiptAsync(receipt, cancellationToken);
        }
        catch
        {
            // The sale is already stored. A receipt failure must not undo it.
        }

        return new CounterSaleResultDto
        {
            TaxAmount = quote.TaxAmount,
            Bill = new BillDto
            {
                Id = billId,
                Number = billNumber,
                Status = BillStatus.Paid,
                CustomerId = customer.Id,
                CustomerName = customer.Name,
                Subtotal = quote.Subtotal,
                DiscountAmount = quote.DiscountAmount,
                TipAmount = 0,
                TaxAmount = quote.TaxAmount,
                ImpoconsumoAmount = quote.TaxAmount,
                Total = quote.TotalDue,
                PaidAtUtc = now,
                InvoiceId = invoiceId,
                InvoiceNumber = invoiceNumber,
                DianConsecutiveNumber = consecutive,
                ReceiptPdfRelativePath = pdf,
                ReceiptXmlRelativePath = xml,
                SalesOrderIds = [orderId],
            },
        };
    }

    private async Task<List<PricedLine>> PriceLinesAsync(CounterSaleDto dto, CancellationToken cancellationToken)
    {
        if (dto.Lines.Count == 0)
            throw new InvalidOperationException("Agregue al menos un producto.");

        var ids = dto.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Include(p => p.ProductType)
            .Where(p => ids.Contains(p.Id) && p.IsActive)
            .ToListAsync(cancellationToken);
        if (products.Count != ids.Count)
            throw new InvalidOperationException("Uno o más productos no existen o están inactivos.");

        var byId = products.ToDictionary(p => p.Id);
        return dto.Lines.Select(line =>
        {
            var product = byId[line.ProductId];
            var unitPrice = line.UnitPrice ?? product.UnitPrice;
            var lineTotal = decimal.Round(line.Quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
            return new PricedLine(product, line.Quantity, unitPrice, lineTotal, 0);
        }).ToList();
    }

    private static CounterSaleQuoteDto ToQuote(List<PricedLine> lines, decimal requestedDiscount)
    {
        var subtotal = decimal.Round(lines.Sum(l => l.LineTotal), 2, MidpointRounding.AwayFromZero);
        var discount = decimal.Round(Math.Max(0, requestedDiscount), 2, MidpointRounding.AwayFromZero);
        if (discount > subtotal)
            throw new InvalidOperationException("El descuento no puede superar el subtotal.");

        var discountedShare = subtotal <= 0 ? 0 : (subtotal - discount) / subtotal;
        decimal tax = 0;
        var quoted = new List<CounterSaleQuoteLineDto>();
        foreach (var line in lines)
        {
            var discounted = decimal.Round(line.LineTotal * discountedShare, 2, MidpointRounding.AwayFromZero);
            var lineTax = ExtractIncludedTax(discounted, line.Product.TaxPercent);
            tax += lineTax;
            line.TaxAmount = lineTax;
            quoted.Add(new CounterSaleQuoteLineDto
            {
                ProductId = line.Product.Id,
                Name = line.Product.Name,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                TaxPercent = line.Product.TaxPercent,
                LineTotal = line.LineTotal,
                TaxAmount = lineTax,
            });
        }

        tax = decimal.Round(tax, 2, MidpointRounding.AwayFromZero);
        return new CounterSaleQuoteDto
        {
            Subtotal = subtotal,
            DiscountAmount = discount,
            TaxAmount = tax,
            TotalDue = decimal.Round(subtotal - discount, 2, MidpointRounding.AwayFromZero),
            Lines = quoted,
        };
    }

    private static decimal ExtractIncludedTax(decimal gross, decimal percent)
    {
        if (gross <= 0 || percent <= 0)
            return 0;
        var baseAmount = decimal.Round(gross / (1m + (percent / 100m)), 2, MidpointRounding.AwayFromZero);
        return decimal.Round(gross - baseAmount, 2, MidpointRounding.AwayFromZero);
    }

    private async Task<Customer> ResolveCustomerAsync(Guid? customerId, CancellationToken cancellationToken)
    {
        if (customerId is { } id)
        {
            var selected = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.IsActive, cancellationToken);
            if (selected is null)
                throw new InvalidOperationException("El cliente no existe o está inactivo.");
            return selected;
        }

        var existing = await _db.Customers.FirstOrDefaultAsync(
            c => c.TaxId == BillService.DefaultCustomerTaxId && c.IsActive,
            cancellationToken);
        if (existing is not null)
            return existing;

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Name = BillService.DefaultCustomerName,
            TaxId = BillService.DefaultCustomerTaxId,
            IsActive = true,
        };
        await _db.Customers.AddAsync(customer, cancellationToken);
        return customer;
    }

    private async Task<TenantSettings> GetOrCreateSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await _db.TenantSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is not null)
            return settings;

        settings = new TenantSettings
        {
            OperationalDayCutoffHour = 0,
            ImpoconsumoPercent = 0,
            InventoryEnabled = false,
            StockControlMode = StockControlMode.ProductUnits,
            Country = "Colombia",
        };
        await _db.TenantSettings.AddAsync(settings, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return settings;
    }

    private async Task<int> AllocateConsecutiveAsync(TenantSettings settings, CancellationToken cancellationToken)
    {
        var maxUsed = await _db.Bills
            .Where(b => b.DianConsecutiveNumber > 0)
            .MaxAsync(b => (int?)b.DianConsecutiveNumber, cancellationToken) ?? 0;

        var next = settings.DianNextConsecutive;
        var hasRange = settings.DianResolutionFrom > 0 && settings.DianResolutionTo >= settings.DianResolutionFrom;
        if (hasRange)
        {
            if (next < settings.DianResolutionFrom)
                next = settings.DianResolutionFrom;
            if (next <= maxUsed)
                next = maxUsed + 1;
            if (next > settings.DianResolutionTo)
                throw new InvalidOperationException(
                    $"Se agotó el rango autorizado por la DIAN ({settings.DianResolutionFrom}–{settings.DianResolutionTo}).");
        }
        else
        {
            if (next <= maxUsed)
                next = maxUsed + 1;
            if (next <= 0)
                next = 1;
        }

        settings.DianNextConsecutive = next + 1;
        _db.TenantSettings.Update(settings);
        return next;
    }

    private async Task<string> GenerateBillNumberAsync(CancellationToken cancellationToken)
    {
        var dayPrefix = $"BILL-{ColombiaTime.NowStamp("yyyyMMdd")}-";
        var latestNumber = await _db.Bills.AsNoTracking()
            .Where(b => b.Number.StartsWith(dayPrefix))
            .OrderByDescending(b => b.Number)
            .Select(b => b.Number)
            .FirstOrDefaultAsync(cancellationToken);

        var next = 1;
        if (latestNumber is not null
            && latestNumber.Length > dayPrefix.Length
            && int.TryParse(latestNumber[dayPrefix.Length..], out var parsed))
        {
            next = parsed + 1;
        }

        return $"{dayPrefix}{next:D4}";
    }

    private async Task<string?> ResolveCashierNameAsync(Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is null)
            return null;
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return null;
        return string.IsNullOrWhiteSpace(user.DisplayName) ? user.Email : user.DisplayName.Trim();
    }

    private async Task EnqueueReceiptAsync(SalesReceiptModel receipt, CancellationToken cancellationToken)
    {
        if (_printJobs is null)
            return;
        try
        {
            var xml = Encoding.UTF8.GetString(SalesReceiptXmlBuilder.BuildXml(receipt));
            await _printJobs.EnqueueAsync(PrintJobKinds.Receipt, PrintJobFormats.SalesReceiptXml, xml, cancellationToken);
        }
        catch
        {
            // Printing is best-effort.
        }
    }

    private sealed class PricedLine
    {
        public PricedLine(Product product, decimal quantity, decimal unitPrice, decimal lineTotal, decimal taxAmount)
        {
            Product = product;
            Quantity = quantity;
            UnitPrice = unitPrice;
            LineTotal = lineTotal;
            TaxAmount = taxAmount;
        }

        public Product Product { get; }
        public decimal Quantity { get; }
        public decimal UnitPrice { get; }
        public decimal LineTotal { get; }
        public decimal TaxAmount { get; set; }
    }
}
