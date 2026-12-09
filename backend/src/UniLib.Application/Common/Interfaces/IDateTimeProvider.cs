namespace UniLib.Application.Common.Interfaces;

/// <summary>
/// Nguồn thời gian duy nhất cho nghiệp vụ. Không gọi DateTime.Now trực tiếp trong handler / domain,
/// để test được ca trễ hạn và chỉnh ngày giả lập khi demo (spec mục 10).
/// </summary>
public interface IDateTimeProvider
{
    /// <summary>Thời điểm hiện tại (UTC), đã cộng độ lệch giả lập.</summary>
    DateTime UtcNow { get; }
    /// <summary>Ngày hôm nay theo giờ Việt Nam, dùng cho hạn trả, hạn thẻ.</summary>
    DateOnly Today { get; }
    /// <summary>Số ngày đang giả lập lệch so với ngày thật (0 = ngày thật).</summary>
    int OffsetDays { get; }
}

/// <summary>Chỉnh ngày giả lập. Chỉ dùng ở môi trường Development (demo trễ hạn, thẻ hết hạn).</summary>
public interface IClockSimulator
{
    void SetOffsetDays(int days);
}
