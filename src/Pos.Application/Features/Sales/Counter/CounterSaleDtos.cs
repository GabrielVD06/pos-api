using System.ComponentModel.DataAnnotations;
using Pos.Application.Features.Sales.Bills;
using Pos.Domain.Enums;

namespace Pos.Application.Features.Sales.Counter;

public sealed class CounterSaleLineDto
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(0.0001, double.MaxValue)]
    public decimal Quantity { get; set; }

    /// <summary>Optional price override. Null uses the product price.</summary>
    [Range(0, double.MaxValue)]
    public decimal? UnitPrice { get; set; }
}

public sealed class CounterSalePaymentDto
{
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    [MaxLength(120)]
    public string? ExternalReference { get; set; }
}

public sealed class CounterSaleDto
{
    public Guid? CustomerId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? DiscountAmount { get; set; }

    [MinLength(1)]
    public List<CounterSaleLineDto> Lines { get; set; } = [];

    [MinLength(1)]
    public List<CounterSalePaymentDto> Payments { get; set; } = [];

    public bool PrintReceipt { get; set; } = true;
}

public sealed class CounterSaleQuoteDto
{
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalDue { get; set; }
    public IReadOnlyList<CounterSaleQuoteLineDto> Lines { get; set; } = [];
}

public sealed class CounterSaleQuoteLineDto
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal LineTotal { get; set; }
    public decimal TaxAmount { get; set; }
}

public sealed class CounterSaleResultDto
{
    public BillDto Bill { get; set; } = null!;
    public decimal TaxAmount { get; set; }
}
