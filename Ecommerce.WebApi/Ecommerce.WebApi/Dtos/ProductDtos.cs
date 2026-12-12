namespace Ecommerce.WebApi.Dtos
{
    #region request
    public record CreateProductRequest(
        int categoryId,
        string name,
        decimal price,
        int stockQuantity,
        IFormFile image
        );
    public record ReturnProductRequest(String categoryId);
    #endregion

    #region responses
    public record GetProductResponse(
        int productId,
        string categoryId,
        string categoryName,
        string name,
        decimal price,
        int stockQuantity,
        string imageUrl
        );
    #endregion
}
