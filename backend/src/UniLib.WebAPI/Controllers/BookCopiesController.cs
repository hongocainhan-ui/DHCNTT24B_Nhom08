using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Common.Results;
using UniLib.Application.Features.Catalog;

namespace UniLib.WebAPI.Controllers;

/// <summary>
/// Danh sách bản sao của một đầu sách công khai và khu vực thủ thư dùng chung.
/// Controller mỏng: chỉ gửi Query qua MediatR.
/// </summary>
[Route("api/v1/books/{bookId:guid}/copies")]
public sealed class BookCopiesController : ApiControllerBase
{
    /// <summary>GET /books/{bookId}/copies — mã vạch, trạng thái, tình trạng và kệ của từng cuốn.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CopyDto>>> List(Guid bookId, CancellationToken cancellationToken) =>
        FromResult(await Sender.Send(new GetBookCopiesQuery(bookId), cancellationToken));
}
