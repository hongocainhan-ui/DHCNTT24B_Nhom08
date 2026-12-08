using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Features.DevTools;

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
}
