using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using UniLib.Application.Common.Results;

namespace UniLib.Application.Common.Behaviors;

/// <summary>Mắt xích 1 của chuỗi Chain of Responsibility: ghi log tên request, thời gian xử lý và lỗi.</summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int SlowRequestMs = 500;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var response = await next(cancellationToken);
            stopwatch.Stop();

            if (response is Result { IsFailure: true } failed)
                logger.LogInformation("{Request} thất bại sau {Elapsed} ms: {Code} {Message}",
                    name, stopwatch.ElapsedMilliseconds, failed.Error!.Code, failed.Error.Message);
            else if (stopwatch.ElapsedMilliseconds > SlowRequestMs)
                logger.LogWarning("{Request} chạy chậm: {Elapsed} ms", name, stopwatch.ElapsedMilliseconds);
            else
                logger.LogInformation("{Request} xong trong {Elapsed} ms", name, stopwatch.ElapsedMilliseconds);

            return response;
        }
        catch (Exception ex)
        {
            logger.LogWarning("{Request} ném {Exception} sau {Elapsed} ms: {Message}",
                name, ex.GetType().Name, stopwatch.ElapsedMilliseconds, ex.Message);
            throw;
        }
    }
}
