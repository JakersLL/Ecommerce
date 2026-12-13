namespace Ecommerce.WebApi.Dtos
{
    #region request
    public record RegisterRequest(
        string fullName,
        string email,
        string password
        );

    public record LoginRequest(
        string email,
        string password
        );
    #endregion

    #region responses
    public record AuthResponse(
        string token,
        DateTime expiresAt,
        int userId,
        string fullName,
        string email,
        string role
        );
    #endregion
}
