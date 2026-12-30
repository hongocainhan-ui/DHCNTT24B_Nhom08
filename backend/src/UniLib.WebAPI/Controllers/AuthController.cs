using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UniLib.Application.Features.Auth;

namespace UniLib.WebAPI.Controllers;

/// <summary>Xác thực tài khoản (BR-01, BR-03): đăng nhập, refresh token, đăng xuất, quên/đặt lại mật khẩu.</summary>
public sealed class AuthController : ApiControllerBase
{
    /// <summary>POST /api/v1/auth/login</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    public async Task<ActionResult<AuthTokenDto>> Login(LoginCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    /// <summary>POST /api/v1/auth/refresh</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenDto>> Refresh(RefreshTokenCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    /// <summary>POST /api/v1/auth/logout</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult> Logout(LogoutCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    /// <summary>POST /api/v1/auth/forgot-password</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    /// <summary>POST /api/v1/auth/reset-password</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<ActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));
}
