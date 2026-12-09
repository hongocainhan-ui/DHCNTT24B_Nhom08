using MediatR;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;

namespace UniLib.Application.Common.Behaviors;

/// <summary>
/// Mắt xích 3: bọc mỗi Command trong một transaction. Thành công → commit; trả Result thất bại
/// hoặc ném exception → rollback, không ghi gì xuống CSDL. Query đi thẳng, không mở transaction.
/// Nhờ vậy vd. phiếu nhập sinh bản sao và cập nhật số đếm (BR-13) luôn cùng thành công hoặc cùng hủy.
/// </summary>
public sealed class TransactionBehavior<TRequest, TResponse>(IApplicationDbContext db)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Query, hoặc command lồng trong một transaction đã mở → không mở thêm.
        if (request is not IBaseCommand || db.HasActiveTransaction)
            return await next(cancellationToken);

        await using var transaction = await db.BeginTransactionAsync(cancellationToken);

        var response = await next(cancellationToken); // exception → transaction tự rollback khi dispose

        if (response is Result { IsFailure: true })
            await transaction.RollbackAsync(cancellationToken);
        else
            await transaction.CommitAsync(cancellationToken);

        return response;
    }
}
