namespace AzureContentUnderstandingDemo.Models;

public class RomanianReceiptResponse
{
    public string? MerchantName { get; set; }
    public string? MerchantAddress { get; set; }
    public string? MerchantPhoneNumber { get; set; }
    public string? TaxId { get; set; }
    public string? ReceiptNumber { get; set; }
    public DateTime? TransactionDate { get; set; }
    public DateTime? TransactionTime { get; set; }
    public List<ReceiptItem> Items { get; set; } = new();
    public decimal? Subtotal { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? Total { get; set; }
    public string? PaymentMethod { get; set; }
    public Dictionary<string, string> AdditionalFields { get; set; } = new();
}

public class ReceiptItem
{
    public string? Description { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? TotalPrice { get; set; }
    public decimal? TaxRate { get; set; }
}
