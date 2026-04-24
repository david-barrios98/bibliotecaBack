using Application.Common.Responses;
using Application.Common.Exceptions;

namespace Api.Middlewares
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IWebHostEnvironment _env;

        public ExceptionMiddleware(RequestDelegate next, IWebHostEnvironment env)
        {
            _next = next;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);

                if (context.Response.StatusCode == StatusCodes.Status404NotFound && !context.Response.HasStarted)
                {
                    context.Response.ContentType = "application/json";
                    var response = ApiResponse<string>.Fail(new List<string> { "El recurso solicitado no fue encontrado." });
                    await context.Response.WriteAsJsonAsync(response);
                }
                else if ((context.Response.StatusCode == StatusCodes.Status401Unauthorized ||
                          context.Response.StatusCode == StatusCodes.Status403Forbidden) &&
                         !context.Response.HasStarted)
                {
                    // Fallback por si algún handler/middleware devuelve 401/403 sin body
                    context.Response.ContentType = "application/json";
                    var msg = context.Response.StatusCode == StatusCodes.Status401Unauthorized
                        ? "No autenticado. Envíe un token válido en el header Authorization."
                        : "No autorizado para este recurso.";
                    var response = ApiResponse<string>.Fail(new List<string> { msg });
                    await context.Response.WriteAsJsonAsync(response);
                }
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            // Determinamos el status code
            context.Response.StatusCode = exception switch
            {
                ConflictAppException => StatusCodes.Status409Conflict,
                BadRequestAppException => StatusCodes.Status400BadRequest,
                UnauthorizedAppException => StatusCodes.Status401Unauthorized,
                UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
                NotFoundAppException => StatusCodes.Status404NotFound,
                InvalidOperationException => StatusCodes.Status409Conflict, // compat: legacy
                KeyNotFoundException => StatusCodes.Status404NotFound,      // compat: legacy
                ArgumentException => StatusCodes.Status400BadRequest,      // compat: legacy
                _ => StatusCodes.Status500InternalServerError
            };

            var errors = new List<string> { exception.Message };
            var response = ApiResponse<string>.Fail(errors);
            return context.Response.WriteAsJsonAsync(response);
        }
    }
}