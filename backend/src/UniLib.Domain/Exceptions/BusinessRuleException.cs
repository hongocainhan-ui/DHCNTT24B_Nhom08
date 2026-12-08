namespace UniLib.Domain.Exceptions;

/// <summary>
/// Vi phạm một quy tắc nghiệp vụ BR-xx. API trả về 422 kèm mã quy tắc, vd.
/// <c>throw new BusinessRuleException("BR-21", "Chỉ được giữ tối đa 5 cuốn (đang giữ 4, thêm 2).", "Vượt quá hạn mức mượn");</c>
/// </summary>
public class BusinessRuleException(string code, string message, string? title = null) : Exception(message)
{
    /// <summary>Mã quy tắc, vd. "BR-21".</summary>
    public string Code { get; } = code;
    /// <summary>Tiêu đề ngắn hiển thị cho người dùng; mặc định "Vi phạm quy tắc nghiệp vụ".</summary>
    public string? Title { get; } = title;
}
