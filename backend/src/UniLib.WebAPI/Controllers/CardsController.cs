using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UniLib.Application.Features.Cards;

namespace UniLib.WebAPI.Controllers;

/// <summary>Vòng đời thẻ bạn đọc QR: gia hạn, cấp lại, khóa, mở khóa, hủy, lịch sử, in PDF, xác thực QR (BR-40 → BR-45).</summary>
[Authorize(Policy = "Staff")]
public sealed class CardsController : ApiControllerBase
{
    /// <summary>POST /api/v1/cards/{id}/renew — gia hạn thẻ (BR-44)</summary>
    [HttpPost("{id:guid}/renew")]
    public async Task<ActionResult<CardDto>> Renew(Guid id, [FromBody] CardNoteBody? body, CancellationToken ct) =>
        FromResult(await Sender.Send(new RenewCardCommand(id, body?.Note), ct));

    /// <summary>POST /api/v1/cards/{id}/reissue — cấp lại thẻ, vô hiệu QR cũ (BR-45)</summary>
    [HttpPost("{id:guid}/reissue")]
    public async Task<ActionResult<CardDto>> Reissue(Guid id, [FromBody] CardNoteBody? body, CancellationToken ct) =>
        FromResult(await Sender.Send(new ReissueCardCommand(id, body?.Note), ct));

    /// <summary>POST /api/v1/cards/{id}/lock — khóa thẻ tạm thời (BR-45)</summary>
    [HttpPost("{id:guid}/lock")]
    public async Task<ActionResult<CardDto>> Lock(Guid id, [FromBody] LockCardBody body, CancellationToken ct) =>
        FromResult(await Sender.Send(new LockCardCommand(id, body.Reason), ct));

    /// <summary>POST /api/v1/cards/{id}/unlock — mở khóa thẻ (spec 7.1)</summary>
    [HttpPost("{id:guid}/unlock")]
    public async Task<ActionResult<CardDto>> Unlock(Guid id, [FromBody] CardNoteBody? body, CancellationToken ct) =>
        FromResult(await Sender.Send(new UnlockCardCommand(id, body?.Note), ct));

    /// <summary>POST /api/v1/cards/{id}/revoke — hủy thẻ vĩnh viễn (BR-45)</summary>
    [HttpPost("{id:guid}/revoke")]
    public async Task<ActionResult<CardDto>> Revoke(Guid id, [FromBody] CardNoteBody? body, CancellationToken ct) =>
        FromResult(await Sender.Send(new RevokeCardCommand(id, body?.Note), ct));

    /// <summary>GET /api/v1/cards/{id}/events — lịch sử thao tác thẻ</summary>
    [HttpGet("{id:guid}/events")]
    public async Task<ActionResult<IReadOnlyList<CardEventDto>>> GetEvents(Guid id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetCardEventsQuery(id), ct));

    /// <summary>GET /api/v1/cards/{id}/print — xuất file PDF thẻ để in</summary>
    [HttpGet("{id:guid}/print")]
    [Produces("application/pdf")]
    public async Task<IActionResult> PrintPdf(Guid id, CancellationToken ct)
    {
        var result = await Sender.Send(new PrintCardQuery(id), ct);
        if (result.IsFailure) return Problem(result.Error!);
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    /// <summary>POST /api/v1/cards/verify — quét và xác thực mã QR thẻ bạn đọc (BR-43)</summary>
    [HttpPost("verify")]
    [EnableRateLimiting("cards-verify")]
    public async Task<ActionResult<CardVerifyDto>> Verify(VerifyCardQrCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    public sealed record CardNoteBody(string? Note);
    public sealed record LockCardBody(string Reason);
}
