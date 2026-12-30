using Hangfire;

namespace UniLib.Infrastructure.Jobs;

/// <summary>
/// Nơi đăng ký các job chạy định kỳ (spec mục 13). Mỗi job là một class trong thư mục Jobs/,
/// lấy ngày qua IDateTimeProvider để chạy đúng cả khi đang giả lập ngày.
/// </summary>
public static class RecurringJobs
{
    private static readonly TimeZoneInfo VietnamTime =
        TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Ho_Chi_Minh", out var tz) ? tz
        : TimeZoneInfo.TryFindSystemTimeZoneById("SE Asia Standard Time", out tz) ? tz
        : TimeZoneInfo.Utc;

    public static void Register(IRecurringJobManager jobs)
    {
        // Ái Nhân (Nên có): phiếu đặt trước quá hạn lấy → PickupExpired, 30 phút / lần (BR-25).
        jobs.AddOrUpdate<PickupExpiryJob>("pickup-expiry", job => job.RunAsync(CancellationToken.None),
            "*/30 * * * *", new RecurringJobOptions { TimeZone = VietnamTime });

        // Ái Nhân (Nên có): nhắc sách sắp đến hạn / quá hạn lúc 08:00 mỗi ngày.
        jobs.AddOrUpdate<DueReminderJob>("due-reminder", job => job.RunAsync(CancellationToken.None),
            "0 8 * * *", new RecurringJobOptions { TimeZone = VietnamTime });

        // Ví dụ (Kim Ngân, tuần 4): thẻ quá hạn → Expired lúc 00:05 mỗi ngày (BR-46)
        // jobs.AddOrUpdate<CardExpiryJob>("card-expiry", job => job.RunAsync(CancellationToken.None),
        //     "5 0 * * *", new RecurringJobOptions { TimeZone = VietnamTime });
    }
}
