namespace Ecommerce.WebApi.Dtos
{
    #region request
    public record CreateUserRequest(
        string fullName,
        string email,
        string password,
        int roleId,
        bool isActive
        );

    // newPassword es opcional: si viene vacío no se cambia la contraseña.
    public record UpdateUserRequest(
        string fullName,
        int roleId,
        bool isActive,
        string? newPassword
        );

    public record CreateRoleRequest(
        string name,
        string? description
        );

    public record UpdateOrderStatusRequest(
        string status
        );
    #endregion

    #region responses
    public record UserResponse(
        int userId,
        string fullName,
        string email,
        int roleId,
        string role,
        bool isActive,
        string createdAt
        );

    public record RoleResponse(
        int roleId,
        string name,
        string? description,
        int userCount,
        bool isSystem
        );
    #endregion
}
