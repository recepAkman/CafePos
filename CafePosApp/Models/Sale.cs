namespace CafePosApp.Models;

public sealed class Sale
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public int TableNo { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public bool IsCancelled { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
}

public sealed class SaleItem
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public int ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public int Qty { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed class SalesSummary
{
    public decimal TotalRevenue { get; set; }
    public decimal CashTotal { get; set; }
    public decimal CardTotal { get; set; }
}

public sealed class ProductSalesSummary
{
    public string ProductName { get; set; } = string.Empty;
    public int TotalQty { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class TableSalesSummary
{
    public int TableNo { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class CancelledSaleSummary
{
    public DateTime CreatedAt { get; set; }
    public int TableNo { get; set; }
    public decimal Total { get; set; }
    public string? CancelReason { get; set; }
}
