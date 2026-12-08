using Hangfire;

namespace UniLib.Infrastructure.Jobs;

/// <summary>
/// Nơi đăng ký các job chạy định kỳ (spec mục 13). Mỗi job là một class trong thư mục Jobs/,
/// lấy ngày qua IDateTimeProvider để chạy đúng cả khi đang giả lập ngày.
/// </summary>
public static class RecurringJobs
{
    public static void Register(IRecurringJobManager jobs)
    {
        // Ví dụ (Kim Ngân, tuần 4): thẻ quá hạn → Expired lúc 00:05 mỗi ngày (BR-46)
        // jobs.AddOrUpdate<CardExpiryJob>("card-expiry", job => job.RunAsync(CancellationToken.None),
        //     "5 0 * * *", new RecurringJobOptions { TimeZone = VietnamTime });
    }
}
