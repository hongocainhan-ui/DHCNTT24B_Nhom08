using UniLib.Application.Common.Interfaces;

namespace UniLib.Infrastructure.Services;

/// <summary>
/// Đồng hồ hệ thống theo giờ Việt Nam, có thể lệch đi N ngày để demo (đăng ký singleton).
/// Độ lệch chỉ nằm trong bộ nhớ: khởi động lại API là về ngày thật.
/// </summary>
public sealed class SystemDateTimeProvider(TimeProvider timeProvider) : IDateTimeProvider, IClockSimulator
{
    private static readonly TimeZoneInfo VietnamTime = FindVietnamTimeZone();
    private int _offsetDays;

    public int OffsetDays => Volatile.Read(ref _offsetDays);

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime.AddDays(OffsetDays);

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, VietnamTime));

    public void SetOffsetDays(int days) => Volatile.Write(ref _offsetDays, days);

    private static TimeZoneInfo FindVietnamTimeZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz)) return tz;
        }
        return TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7");
    }
}
