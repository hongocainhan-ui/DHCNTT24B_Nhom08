using UniLib.Domain.Exceptions;

namespace UniLib.Domain.ValueObjects;

/// <summary>
/// Kết quả kiểm tra "bạn đọc có được mượn không" (BR-21, BR-22, BR-43).
/// Không ném lỗi ngay để màn hình Quầy mượn hiển thị được lý do trước khi thủ thư quét sách;
/// handler gọi <see cref="ThrowIfFailed"/> khi cần dừng hẳn.
/// </summary>
public sealed record BorrowCheck
{
    public bool IsAllowed { get; }
    /// <summary>Mã quy tắc bị vi phạm, vd. "BR-21". Null khi được mượn.</summary>
    public string? Code { get; }
    public string? Message { get; }

    private BorrowCheck(bool isAllowed, string? code, string? message)
    {
        IsAllowed = isAllowed;
        Code = code;
        Message = message;
    }

    public static BorrowCheck Ok() => new(true, null, null);

    public static BorrowCheck Fail(string code, string message) => new(false, code, message);

    /// <summary>Ném <see cref="BusinessRuleException"/> (API trả 422 kèm mã BR) nếu không được mượn.</summary>
    public void ThrowIfFailed()
    {
        if (!IsAllowed)
            throw new BusinessRuleException(Code!, Message!, "Không đủ điều kiện mượn sách");
    }
}
