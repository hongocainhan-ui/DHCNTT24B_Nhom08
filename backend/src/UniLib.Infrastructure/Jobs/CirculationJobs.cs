using MediatR;
using UniLib.Application.Features.Circulation;

namespace UniLib.Infrastructure.Jobs;

/// <summary>
/// (Nên có) 30 phút / lần: phiếu đặt trước quá hạn đến nhận → PickupExpired, bản sao về Sẵn sàng (BR-25).
/// Job chỉ gửi Command qua MediatR nên vẫn đi qua Logging → Validation → Transaction như API.
/// </summary>
public sealed class PickupExpiryJob(ISender sender)
{
    public Task RunAsync(CancellationToken cancellationToken) => sender.Send(new ExpirePickupsCommand(), cancellationToken);
}

/// <summary>(Nên có) 08:00 hằng ngày: nhắc sách còn 2 ngày đến hạn, đếm sách quá hạn.</summary>
public sealed class DueReminderJob(ISender sender)
{
    public Task RunAsync(CancellationToken cancellationToken) => sender.Send(new RunDueReminderQuery(), cancellationToken);
}
