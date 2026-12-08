using MediatR;
using UniLib.Application.Common.Results;

namespace UniLib.Application.Common.Messaging;

/// <summary>Đánh dấu request ghi dữ liệu — TransactionBehavior bọc các request này trong một transaction.</summary>
public interface IBaseCommand;

/// <summary>Lệnh ghi dữ liệu, không trả giá trị (CQRS: phía Command).</summary>
public interface ICommand : IRequest<Result>, IBaseCommand;

/// <summary>Lệnh ghi dữ liệu, trả về giá trị khi thành công.</summary>
public interface ICommand<TResponse> : IRequest<Result<TResponse>>, IBaseCommand;

/// <summary>Truy vấn chỉ đọc (CQRS: phía Query). Không mở transaction.</summary>
public interface IQuery<TResponse> : IRequest<Result<TResponse>>;

public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand, Result>
    where TCommand : ICommand;

public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, Result<TResponse>>
    where TCommand : ICommand<TResponse>;

public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, Result<TResponse>>
    where TQuery : IQuery<TResponse>;
