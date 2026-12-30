using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Features.Account;

namespace UniLib.WebAPI.Controllers;

/// <summary>Quản lý tài khoản nhân viên (chỉ Admin tạo tài khoản thủ thư — BR-01).</summary>
[Authorize(Policy = "Admin")]
public sealed class UsersController : ApiControllerBase
{
    /// <summary>POST /api/v1/users/staff</summary>
    [HttpPost("staff")]
    public async Task<ActionResult<StaffCreatedDto>> CreateStaff(CreateStaffCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        if (result.IsFailure) return Problem(result.Error!);
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }
}
