namespace Ecommerce.WebApi.Middleware
{
    /// <summary>
    /// Error de regla de negocio. El middleware lo convierte en una respuesta
    /// JSON { "message": "..." } con el código HTTP indicado (400 por defecto).
    /// </summary>
    public class BusinessException(string message, int statusCode = StatusCodes.Status400BadRequest)
        : Exception(message)
    {
        public int StatusCode { get; } = statusCode;
    }
}
