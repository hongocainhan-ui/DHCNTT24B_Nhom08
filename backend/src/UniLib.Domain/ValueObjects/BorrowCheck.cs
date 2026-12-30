namespace UniLib.Domain.ValueObjects;

/// <summary>Kết quả kiểm tra điều kiện mượn sách (BR-21, BR-22, BR-43).</summary>
public sealed record BorrowCheck(bool Allowed, string? Code = null, string? Message = null)
{
    public static BorrowCheck Ok() => new(true);
    public static BorrowCheck Fail(string code, string message) => new(false, code, message);
}
