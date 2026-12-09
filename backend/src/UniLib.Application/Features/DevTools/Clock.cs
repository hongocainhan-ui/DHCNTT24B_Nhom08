using FluentValidation;
using MediatR;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;

namespace UniLib.Application.Features.DevTools;

/// <summary>Ngày giờ hệ thống đang dùng (có thể đang giả lập).</summary>
public sealed record ClockDto(DateTime UtcNow, DateOnly Today, int OffsetDays);

// ----- Xem ngày giả lập -----
public sealed record GetClockQuery : IQuery<ClockDto>;

internal sealed class GetClockQueryHandler(IDateTimeProvider clock) : IQueryHandler<GetClockQuery, ClockDto>
{
    public Task<Result<ClockDto>> Handle(GetClockQuery request, CancellationToken cancellationToken) =>
        Task.FromResult<Result<ClockDto>>(new ClockDto(clock.UtcNow, clock.Today, clock.OffsetDays));
}

// ----- Chỉnh ngày giả lập (demo R5: trả trễ 3 ngày; R6: thẻ quá hạn) -----
/// <summary>
/// Không phải ICommand vì không ghi CSDL (chỉ đổi đồng hồ trong bộ nhớ) nên không cần transaction.
/// </summary>
public sealed record SetClockOffsetCommand(int OffsetDays) : IRequest<Result<ClockDto>>;

internal sealed class SetClockOffsetCommandValidator : AbstractValidator<SetClockOffsetCommand>
{
    public SetClockOffsetCommandValidator()
    {
        RuleFor(x => x.OffsetDays)
            .InclusiveBetween(-365, 1000)
            .WithMessage("Số ngày lệch phải nằm trong khoảng -365 đến 1000.");
    }
}

internal sealed class SetClockOffsetCommandHandler(IClockSimulator simulator, IDateTimeProvider clock)
    : IRequestHandler<SetClockOffsetCommand, Result<ClockDto>>
{
    public Task<Result<ClockDto>> Handle(SetClockOffsetCommand request, CancellationToken cancellationToken)
    {
        simulator.SetOffsetDays(request.OffsetDays);
        return Task.FromResult<Result<ClockDto>>(new ClockDto(clock.UtcNow, clock.Today, clock.OffsetDays));
    }
}
