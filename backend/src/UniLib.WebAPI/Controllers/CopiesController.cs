using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Common.Results;
using UniLib.Application.Features.Catalog;

namespace UniLib.WebAPI.Controllers;

/// <summary>
/// Thao tác trên từng bản sao vật lý (R3): sửa trạng thái/tình trạng/kệ và xem lịch sử mượn trả.
/// </summary>
[Route("api/v1/copies")]
public sealed class CopiesController : ApiControllerBase
{
    /// <summary>GET /copies/{id}/history — lịch sử mượn, hạn trả, ngày trả của cuốn này.</summary>
    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<IReadOnlyList<CopyHistoryItemDto>>> History(
        Guid id, CancellationToken cancellationToken) =>
        FromResult(await Sender.Send(new GetCopyHistoryQuery(id), cancellationToken));

    /// <summary>PATCH /copies/{id} — cập nhật trạng thái, tình trạng hoặc kệ; không gửi trường không đổi.</summary>
    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<CopyDto>> Patch(
        Guid id,
        [FromBody] UpdateBookCopyRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateBookCopyCommand(
            id, request.Status, request.Condition, request.ShelfId);

        return FromResult(await Sender.Send(command, cancellationToken));
    }
}
