namespace Ecommerce.WebApi.Dtos
{
    #region request
    // El total y los precios los calcula el servidor a partir de la base de datos:
    // el cliente solo indica qué productos y cuántas unidades.
    public record CreateOrderRequest(
        IEnumerable<CreateOrderDetailRequest> details,
        string paymentMethod,
        string deliveryName,
        string deliveryPhone,
        string deliveryAddress,
        string? notes
        );

    public record CreateOrderDetailRequest(
        int productId,
        int quantity
        );

    #endregion

    #region responses
    public record CreateOrderResponse(
        int orderId,
        bool receiptQueued
        );

    public record GetOrderResponse(
        int orderId,
        string date,
        decimal totalAmount,
        string customerName,
        string paymentMethod,
        string status,
        string? deliveryName,
        string? deliveryPhone,
        string? deliveryAddress,
        string? notes,
        IEnumerable<GetOrderDetailResponse> details
        );

    public record GetOrderDetailResponse(
        string imageUrl,
        string productName,
        int quantity,
        decimal total
        );
    #endregion
}
