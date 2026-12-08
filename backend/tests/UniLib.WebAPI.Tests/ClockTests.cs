using UniLib.Infrastructure.Services;

namespace UniLib.WebAPI.Tests;

public class ClockTests
{
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void Today_TinhTheoGioVietNam()
    {
        // 18:00 UTC ngày 07/12 = 01:00 sáng 08/12 giờ Việt Nam.
        var clock = new SystemDateTimeProvider(new FixedTimeProvider(new(2026, 12, 7, 18, 0, 0, TimeSpan.Zero)));

        Assert.Equal(new DateOnly(2026, 12, 8), clock.Today);
    }

    [Fact]
    public void GiaLapLechNgay_CongVaoNgayHienTai_VaVeLaiDuoc()
    {
        var clock = new SystemDateTimeProvider(new FixedTimeProvider(new(2026, 12, 7, 3, 0, 0, TimeSpan.Zero)));

        clock.SetOffsetDays(17);
        Assert.Equal(new DateOnly(2026, 12, 24), clock.Today);
        Assert.Equal(17, clock.OffsetDays);

        clock.SetOffsetDays(0);
        Assert.Equal(new DateOnly(2026, 12, 7), clock.Today);
    }
}
