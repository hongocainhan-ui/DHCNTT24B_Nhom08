namespace UniLib.Domain.ValueObjects;

/// <summary>
/// Các con số nghiệp vụ của phần mượn / trả / phạt, lấy từ bảng system_configs (spec mục 3).
/// Domain chỉ nhận con số qua đây, không tự đọc CSDL; Application nạp bằng
/// <c>ISystemConfigProvider.GetLoanPolicyAsync()</c>.
/// </summary>
public sealed record LoanPolicy(
    int MaxBooksPerReader,
    int LoanDays,
    decimal LateFeePerDay,
    decimal DamageMinorRate,
    decimal DamageHeavyRate,
    int RenewDays = 7,
    int MaxRenewals = 2,
    int CancelWindowHours = 3,
    int PickupGraceHours = 24)
{
    /// <summary>
    /// Giá trị mặc định đúng như dữ liệu mẫu: 5 cuốn, 14 ngày, 1.000đ/ngày, hư nhẹ 50%, hư nặng / mất 100%,
    /// gia hạn +7 ngày tối đa 2 lần, hủy đặt trong 3 giờ, giữ sách thêm 24 giờ.
    /// </summary>
    public static LoanPolicy Default { get; } = new(5, 14, 1000m, 0.5m, 1.0m);
}
