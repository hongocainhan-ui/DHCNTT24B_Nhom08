using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UniLib.Application.Common.Exceptions;
using UniLib.Application.Common.Results;
using UniLib.Domain.Exceptions;

namespace UniLib.WebAPI.Infrastructure;

/// <summary>
/// Đổi lỗi (Error hoặc exception) thành ProblemDetails đúng định dạng spec mục 12:
/// <c>{ "title": "Vượt quá hạn mức mượn", "status": 422, "code": "BR-21", "detail": "..." }</c>
/// </summary>
public static class ApiProblems
{
    public static ProblemDetails FromError(Error error) =>
        Create((int)error.Type, error.Title ?? DefaultTitle((int)error.Type), error.Code, error.Message);

    /// <summary>Bảng ánh xạ exception → HTTP (spec: 400 · 403 · 404 · 409 · 422; còn lại 500).</summary>
    public static ProblemDetails FromException(Exception exception, bool includeDetails) => exception switch
    {
        ValidationException ex => Validation(ex),
        BusinessRuleException ex => Create(422, ex.Title ?? DefaultTitle(422), ex.Code, ex.Message),
        NotFoundException ex => Create(404, DefaultTitle(404), "NOT_FOUND", ex.Message),
        ConflictException ex => Create(409, DefaultTitle(409), "CONFLICT", ex.Message),
        ForbiddenAccessException ex => Create(403, DefaultTitle(403), "FORBIDDEN", ex.Message),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
            Create(409, DefaultTitle(409), "CONFLICT", "Dữ liệu bị trùng với bản ghi đã có."),
        DbUpdateConcurrencyException =>
            Create(409, DefaultTitle(409), "CONCURRENCY", "Dữ liệu vừa bị người khác thay đổi, hãy tải lại và thử lại."),
        _ => Create(500, DefaultTitle(500), "INTERNAL_ERROR",
            includeDetails ? exception.ToString() : "Có lỗi xảy ra phía máy chủ."),
    };

    private static ProblemDetails Validation(ValidationException ex)
    {
        // Gom lỗi theo tên trường, tên trường viết kiểu camelCase cho khớp JSON front end.
        var errors = ex.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        var problem = Create(400, DefaultTitle(400), "VALIDATION",
            errors.Values.SelectMany(m => m).FirstOrDefault() ?? "Dữ liệu không hợp lệ.");
        problem.Extensions["errors"] = errors;
        return problem;
    }

    private static ProblemDetails Create(int status, string title, string code, string detail)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        problem.Extensions["code"] = code;
        return problem;
    }

    /// <summary>
    /// Bổ sung "code" và tiêu đề tiếng Việt cho lỗi do ASP.NET tự sinh (404 sai đường dẫn, 401, 405…)
    /// để mọi lỗi trả về cùng một định dạng.
    /// </summary>
    public static void EnsureCodeAndTitle(ProblemDetails problem)
    {
        if (problem.Extensions.ContainsKey("code")) return;

        var status = problem.Status ?? 500;
        problem.Title = DefaultTitle(status);
        problem.Extensions["code"] = status switch
        {
            400 => "VALIDATION",
            401 => "UNAUTHORIZED",
            403 => "FORBIDDEN",
            404 => "NOT_FOUND",
            405 => "METHOD_NOT_ALLOWED",
            409 => "CONFLICT",
            >= 500 => "INTERNAL_ERROR",
            _ => $"HTTP_{status}",
        };
    }

    private static string DefaultTitle(int status) => status switch
    {
        400 => "Dữ liệu không hợp lệ",
        401 => "Chưa đăng nhập",
        403 => "Không có quyền",
        404 => "Không tìm thấy",
        405 => "Phương thức không được hỗ trợ",
        409 => "Dữ liệu bị trùng",
        422 => "Vi phạm quy tắc nghiệp vụ",
        _ => "Lỗi máy chủ",
    };

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : string.Join('.', name.Split('.').Select(p =>
            p.Length == 0 ? p : char.ToLowerInvariant(p[0]) + p[1..]));
}
