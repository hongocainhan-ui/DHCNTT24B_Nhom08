namespace UniLib.Application.Common.Results;

/// <summary>Loại lỗi; giá trị chính là mã HTTP trả về (spec mục 10, "Quy ước chung").</summary>
public enum ErrorType
{
    Validation = 400,
    Unauthorized = 401,
    Forbidden = 403,
    NotFound = 404,
    Conflict = 409,
    BusinessRule = 422,
}

/// <summary>Một lỗi có thể đoán trước, trả về qua <see cref="Result"/> thay vì ném exception.</summary>
/// <param name="Code">Mã lỗi: "BR-21" với lỗi nghiệp vụ, hoặc "NOT_FOUND", "CONFLICT"…</param>
/// <param name="Message">Mô tả chi tiết (thành "detail" trong ProblemDetails).</param>
/// <param name="Type">Loại lỗi, quyết định mã HTTP.</param>
/// <param name="Title">Tiêu đề ngắn; để trống thì dùng tiêu đề mặc định theo loại lỗi.</param>
public sealed record Error(string Code, string Message, ErrorType Type, string? Title = null)
{
    public static Error Validation(string message) => new("VALIDATION", message, ErrorType.Validation);
    public static Error Unauthorized(string message) => new("UNAUTHORIZED", message, ErrorType.Unauthorized);
    public static Error NotFound(string message) => new("NOT_FOUND", message, ErrorType.NotFound);
    public static Error Conflict(string message) => new("CONFLICT", message, ErrorType.Conflict);
    public static Error Forbidden(string message) => new("FORBIDDEN", message, ErrorType.Forbidden);

    /// <summary>Lỗi vi phạm quy tắc BR-xx, vd. <c>Error.BusinessRule("BR-21", "...", "Vượt quá hạn mức mượn")</c>.</summary>
    public static Error BusinessRule(string code, string message, string? title = null) =>
        new(code, message, ErrorType.BusinessRule, title);
}
