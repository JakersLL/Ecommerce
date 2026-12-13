namespace Ecommerce.WebApi.Dtos
{
    #region request
    // El total y los precios los calcula el servidor a partir de la base de datos:
    // el cliente solo indica qué productos y cuántas unidades.
    public record CreateOrderRequest(
        IEnumerable<CreateOrderDetailRequest> details
        );

    public record CreateOrderDetailRequest(
        int productId,
        int quantity
        );

    #endregion

    #region responses
    public record GetOrderResponse(
        int orderId,
        string date,
        decimal totalAmount,
        string customerName,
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
