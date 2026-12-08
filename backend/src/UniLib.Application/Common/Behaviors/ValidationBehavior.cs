using FluentValidation;
using MediatR;

namespace UniLib.Application.Common.Behaviors;

/// <summary>
/// Mắt xích 2: chạy mọi FluentValidation validator của request trước khi vào handler.
/// Dữ liệu sai → ném ValidationException → GlobalExceptionHandler trả 400 kèm danh sách lỗi theo từng trường.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any()) return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, cancellationToken)));
        var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();

        if (failures.Count > 0) throw new ValidationException(failures);

        return await next(cancellationToken);
    }
}
