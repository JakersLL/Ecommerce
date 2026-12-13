namespace Ecommerce.WebApi.Middleware
{
    public class ExceptionMiddleware(RequestDelegate _next, ILogger<ExceptionMiddleware> _logger)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (BusinessException ex)
            {
                if (context.Response.HasStarted) throw;

                context.Response.StatusCode = ex.StatusCode;
                await context.Response.WriteAsJsonAsync(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado en {Method} {Path}",
                    context.Request.Method, context.Request.Path);

                if (context.Response.HasStarted) throw;

                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new { message = "Ocurrió un error inesperado. Intenta de nuevo." });
            }
        }
    }
}
