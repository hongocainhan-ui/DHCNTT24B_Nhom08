using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Features.Circulation;
using UniLib.Application.Features.DevTools;
using UniLib.Domain.Enums;

namespace UniLib.WebAPI.Controllers;

/// <summary>
/// Công cụ demo, chỉ có ở môi trường Development: chỉnh ngày giả lập để demo trả trễ (R5)
/// và thẻ hết hạn (R6) mà không cần đổi giờ máy. Ở môi trường khác trả 404.
/// </summary>
public sealed class DevController(IWebHostEnvironment environment) : ApiControllerBase
{
    /// <summary>Xem ngày hệ thống đang dùng.</summary>
    [HttpGet("clock")]
    public async Task<ActionResult<ClockDto>> GetClock(CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return NotFound();
        return FromResult(await Sender.Send(new GetClockQuery(), ct));
    }

    /// <summary>Đặt độ lệch ngày, vd. offsetDays = 17 để một phiếu mượn hôm nay bị trễ 3 ngày. Đặt 0 để về ngày thật.</summary>
    [HttpPut("clock")]
    public async Task<ActionResult<ClockDto>> SetClock(SetClockOffsetCommand command, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return NotFound();
        return FromResult(await Sender.Send(command, ct));
    }

    /// <summary>
    /// Danh sách thẻ kèm token QR hiện tại — copy <c>qrToken</c> dán vào /circulation/checkout khi chưa có
    /// màn hình quét QR. (Thẻ của tôi / ảnh QR thật là /me/card của Kim Ngân.)
    /// </summary>
    [HttpGet("cards")]
    public async Task<ActionResult<IReadOnlyList<DevCardDto>>> GetCards(
        [FromServices] IApplicationDbContext db, [FromServices] IQrTokenService qr, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return NotFound();

        var cards = await db.LibraryCards.AsNoTracking().Include(c => c.Reader)
            .OrderBy(c => c.Reader.ReaderCode).ToListAsync(ct);
        return cards.Select(c => new DevCardDto(c.Reader.ReaderCode, c.Reader.FullName, c.CardNo, c.Status,
            c.ExpiresAt, c.QrVersion, qr.CreateToken(c))).ToList();
    }

    /// <summary>Chạy ngay một job thay vì chờ lịch: <c>pickup-expiry</c> hoặc <c>due-reminder</c>.</summary>
    [HttpPost("jobs/{name}")]
    public async Task<ActionResult<object>> RunJob(string name, [FromServices] ISender sender, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return NotFound();

        switch (name)
        {
            case "pickup-expiry":
                var expired = await sender.Send(new ExpirePickupsCommand(), ct);
                return expired.IsSuccess ? Ok(new { expired = expired.Value }) : Problem(expired.Error!);
            case "due-reminder":
                var reminder = await sender.Send(new RunDueReminderQuery(), ct);
                return reminder.IsSuccess ? Ok(reminder.Value) : Problem(reminder.Error!);
            default:
                return NotFound();
        }
    }

    public sealed record DevCardDto(string ReaderCode, string ReaderName, string CardNo, CardStatus Status,
        DateOnly ExpiresAt, int QrVersion, string QrToken);
}
