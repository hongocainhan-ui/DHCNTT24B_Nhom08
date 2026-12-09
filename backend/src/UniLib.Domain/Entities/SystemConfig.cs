using UniLib.Domain.Common;

namespace UniLib.Domain.Entities;

/// <summary>Các con số nghiệp vụ lưu trong CSDL để đổi mà không sửa code (spec mục 3).</summary>
public class SystemConfig : IAuditable
{
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Tên khóa trong bảng system_configs.</summary>
public static class ConfigKeys
{
    public const string MaxBooksPerReader = nameof(MaxBooksPerReader);
    public const string LoanDays = nameof(LoanDays);
    public const string LateFeePerDay = nameof(LateFeePerDay);
    public const string CardValidMonths = nameof(CardValidMonths);
    public const string CardExpiryWarnDays = nameof(CardExpiryWarnDays);
    public const string RenewDays = nameof(RenewDays);
    public const string MaxRenewals = nameof(MaxRenewals);
    public const string CancelWindowHours = nameof(CancelWindowHours);
    public const string PickupGraceHours = nameof(PickupGraceHours);
    public const string DamageMinorRate = nameof(DamageMinorRate);
    public const string DamageHeavyRate = nameof(DamageHeavyRate);
}
