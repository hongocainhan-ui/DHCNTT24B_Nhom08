using Hangfire;

namespace UniLib.Infrastructure.Jobs;

/// <summary>
/// Nơi đăng ký các job chạy định kỳ (spec mục 13). Mỗi job là một class trong thư mục Jobs/,
/// lấy ngày qua IDateTimeProvider để chạy đúng cả khi đang giả lập ngày.
/// </summary>
public static class RecurringJobs
{
    private static readonly TimeZoneInfo VietnamTime = FindVietnamTimeZone();

    public static void Register(IRecurringJobManager jobs)
    {
        // Kim Ngân (R6, BR-46): thẻ Active quá ngày hết hạn → Expired lúc 00:30 mỗi ngày (spec mục 13).
        jobs.AddOrUpdate<CardExpiryJob>(
            "card-expiry",
            job => job.RunAsync(CancellationToken.None),
            "30 0 * * *",
            new RecurringJobOptions { TimeZone = VietnamTime });
    }

    private static TimeZoneInfo FindVietnamTimeZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz)) return tz;
        }
        return TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7");
    }
}
