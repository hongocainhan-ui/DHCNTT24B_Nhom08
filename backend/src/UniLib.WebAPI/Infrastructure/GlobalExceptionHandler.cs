using Microsoft.AspNetCore.Diagnostics;

namespace UniLib.WebAPI.Infrastructure;

/// <summary>
/// Bắt mọi exception chưa xử lý và trả về ProblemDetails có mã lỗi (code), để front end
/// luôn nhận một định dạng lỗi duy nhất. Lỗi 500 chỉ hiện chi tiết ở môi trường Development.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = ApiProblems.FromException(exception, environment.IsDevelopment());

        if (problem.Status >= 500)
            logger.LogError(exception, "Lỗi chưa xử lý khi gọi {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
