using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Common.Results;
using UniLib.Application.Features.Catalog;

namespace UniLib.WebAPI.Controllers;

/// <summary>
/// Đầu sách (đề bài R3): danh sách tìm lọc phân trang, chi tiết kèm bản sao.
/// Controller mỏng: chỉ gửi Query qua MediatR, đổi Result thành HTTP response.
/// </summary>
public sealed class BooksController : ApiControllerBase
{
    /// <summary>GET /books?q=&amp;categoryId=&amp;available=&amp;sort=&amp;page=&amp;pageSize=</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<BookListItemDto>>> GetList(
        [FromQuery] string? q,
        [FromQuery] Guid? categoryId,
        [FromQuery] bool? available,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        FromResult(await Sender.Send(
            new GetBooksQuery(q, categoryId, available, sort) { Page = page, PageSize = pageSize },
            cancellationToken));

    /// <summary>GET /books/{id}: chi tiết đầu sách + danh sách bản sao; 404 nếu không có.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookDetailDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        FromResult(await Sender.Send(new GetBookByIdQuery(id), cancellationToken));
}
