using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Features.Account;
using UniLib.Application.Features.Cards;

namespace UniLib.WebAPI.Controllers;

/// <summary>Thông tin cá nhân, đổi mật khẩu và thẻ QR của bạn đọc đang đăng nhập.</summary>
[Authorize]
public sealed class MeController : ApiControllerBase
{
    /// <summary>GET /api/v1/me</summary>
    [HttpGet]
    public async Task<ActionResult<MeDto>> GetMe(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetMeQuery(), ct));

    /// <summary>PUT /api/v1/me/password</summary>
    [HttpPut("password")]
    public async Task<ActionResult> ChangePassword(ChangeMyPasswordCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    /// <summary>GET /api/v1/me/card (dành cho bạn đọc)</summary>
    [HttpGet("card")]
    [Authorize(Policy = "Reader")]
    public async Task<ActionResult<CardDto>> GetMyCard(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetMyCardQuery(), ct));

    /// <summary>GET /api/v1/me/card/qr.png (tải ảnh QR PNG của thẻ bạn đọc)</summary>
    [HttpGet("card/qr.png")]
    [Authorize(Policy = "Reader")]
    [Produces("image/png")]
    public async Task<IActionResult> GetMyCardQrPng(CancellationToken ct)
    {
        var result = await Sender.Send(new GetMyCardQrPngQuery(), ct);
        if (result.IsFailure) return Problem(result.Error!);
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }
}
