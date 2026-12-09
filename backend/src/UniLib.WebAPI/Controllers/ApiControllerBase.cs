using MediatR;
using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Common.Results;
using UniLib.WebAPI.Infrastructure;

namespace UniLib.WebAPI.Controllers;

/// <summary>
/// Controller gốc: mọi API nằm dưới /api/v1/... Controller chỉ gửi Command/Query qua MediatR
/// rồi đổi Result thành HTTP response — không viết nghiệp vụ ở đây (controller mỏng).
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    private ISender? _sender;
    protected ISender Sender => _sender ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    /// <summary>Thành công → 200 kèm dữ liệu; thất bại → ProblemDetails theo loại lỗi.</summary>
    protected ActionResult<T> FromResult<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);

    /// <summary>Thành công → 201 Created kèm đường dẫn tới bản ghi mới.</summary>
    protected ActionResult<T> CreatedFromResult<T>(Result<T> result, string actionName, Func<T, object> routeValues) =>
        result.IsSuccess ? CreatedAtAction(actionName, routeValues(result.Value), result.Value) : Problem(result.Error!);

    /// <summary>Thành công → 204 No Content.</summary>
    protected ActionResult FromResult(Result result) =>
        result.IsSuccess ? NoContent() : Problem(result.Error!);

    protected ObjectResult Problem(Error error)
    {
        var problem = ApiProblems.FromError(error);
        return new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" },
        };
    }
}
