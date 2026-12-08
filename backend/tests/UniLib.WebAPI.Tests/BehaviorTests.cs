using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;
using UniLib.Application.Common.Behaviors;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Application.Features.DevTools;

namespace UniLib.WebAPI.Tests;

public class ValidationBehaviorTests
{
    private static ValidationBehavior<SetClockOffsetCommand, Result<ClockDto>> CreateBehavior() =>
        new([new SetClockOffsetCommandValidator()]);

    [Fact]
    public async Task DuLieuSai_NemValidationException_VaKhongGoiHandler()
    {
        var handlerCalled = false;
        RequestHandlerDelegate<Result<ClockDto>> next = _ =>
        {
            handlerCalled = true;
            return Task.FromResult<Result<ClockDto>>(new ClockDto(DateTime.UtcNow, default, 0));
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            CreateBehavior().Handle(new SetClockOffsetCommand(5000), next, CancellationToken.None));

        Assert.False(handlerCalled);
        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(SetClockOffsetCommand.OffsetDays));
    }

    [Fact]
    public async Task DuLieuDung_GoiHandler()
    {
        var expected = new ClockDto(DateTime.UtcNow, default, 17);

        var result = await CreateBehavior().Handle(new SetClockOffsetCommand(17),
            _ => Task.FromResult<Result<ClockDto>>(expected), CancellationToken.None);

        Assert.Equal(expected, result.Value);
    }
}

public class TransactionBehaviorTests
{
    private sealed record SampleCommand : ICommand;
    private sealed record SampleQuery : IQuery<int>;

    private readonly IApplicationDbContext _db = Substitute.For<IApplicationDbContext>();
    private readonly IDbContextTransaction _transaction = Substitute.For<IDbContextTransaction>();

    public TransactionBehaviorTests()
    {
        _db.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_transaction);
    }

    [Fact]
    public async Task Query_KhongMoTransaction()
    {
        var behavior = new TransactionBehavior<SampleQuery, Result<int>>(_db);

        await behavior.Handle(new SampleQuery(), _ => Task.FromResult<Result<int>>(1), CancellationToken.None);

        await _db.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CommandThanhCong_Commit()
    {
        var behavior = new TransactionBehavior<SampleCommand, Result>(_db);

        await behavior.Handle(new SampleCommand(), _ => Task.FromResult(Result.Success()), CancellationToken.None);

        await _transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        await _transaction.DidNotReceive().RollbackAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CommandTraVeLoi_Rollback()
    {
        var behavior = new TransactionBehavior<SampleCommand, Result>(_db);

        await behavior.Handle(new SampleCommand(),
            _ => Task.FromResult(Result.Failure(Error.BusinessRule("BR-21", "Vượt hạn mức"))), CancellationToken.None);

        await _transaction.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
        await _transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CommandNemException_KhongCommit()
    {
        var behavior = new TransactionBehavior<SampleCommand, Result>(_db);

        await Assert.ThrowsAsync<InvalidOperationException>(() => behavior.Handle(new SampleCommand(),
            _ => throw new InvalidOperationException("lỗi"), CancellationToken.None));

        await _transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task DaCoTransaction_KhongMoLong()
    {
        _db.HasActiveTransaction.Returns(true);
        var behavior = new TransactionBehavior<SampleCommand, Result>(_db);

        await behavior.Handle(new SampleCommand(), _ => Task.FromResult(Result.Success()), CancellationToken.None);

        await _db.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }
}
