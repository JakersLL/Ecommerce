namespace Ecommerce.WebApi.Services
{
    public record ReceiptLine(string ProductName, int Quantity, decimal UnitPrice);

    public record ReceiptData(
        int OrderId,
        DateTime Date,
        string CustomerName,
        string CustomerEmail,
        decimal Total,
        IReadOnlyList<ReceiptLine> Lines,
        string DeliveryName,
        string DeliveryPhone,
        string DeliveryAddress,
        string? Notes
        );
}
