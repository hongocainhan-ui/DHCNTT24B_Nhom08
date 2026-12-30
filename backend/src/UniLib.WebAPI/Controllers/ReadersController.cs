using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Common.Results;
using UniLib.Application.Features.Cards;
using UniLib.Application.Features.Readers;
using UniLib.Domain.Enums;

namespace UniLib.WebAPI.Controllers;

/// <summary>Quản lý hồ sơ bạn đọc và cấp thẻ QR mới (BR-02, BR-40).</summary>
[Authorize(Policy = "Staff")]
public sealed class ReadersController : ApiControllerBase
{
    /// <summary>GET /api/v1/readers?q=&amp;cardStatus=&amp;page=&amp;pageSize=</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ReaderListItemDto>>> GetList(
        [FromQuery] string? q,
        [FromQuery] CardStatus? cardStatus,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        FromResult(await Sender.Send(
            new GetReadersQuery(q, cardStatus) { Page = page, PageSize = pageSize }, ct));

    /// <summary>GET /api/v1/readers/{id}</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReaderDetailDto>> GetById(Guid id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetReaderByIdQuery(id), ct));

    /// <summary>POST /api/v1/readers</summary>
    [HttpPost]
    public async Task<ActionResult<ReaderListItemDto>> Create(CreateReaderCommand command, CancellationToken ct) =>
        CreatedFromResult(await Sender.Send(command, ct), nameof(GetById), r => new { id = r.Id });

    /// <summary>PUT /api/v1/readers/{id}</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ReaderListItemDto>> Update(
        Guid id,
        [FromBody] UpdateReaderBody body,
        CancellationToken ct) =>
        FromResult(await Sender.Send(new UpdateReaderCommand(id, body.FullName, body.Email, body.Phone, body.PhotoUrl), ct));

    /// <summary>POST /api/v1/readers/{id}/card — cấp thẻ QR mới (hạn 12 tháng, BR-40)</summary>
    [HttpPost("{id:guid}/card")]
    public async Task<ActionResult<CardDto>> IssueCard(
        Guid id,
        [FromBody] CardNoteBody? body,
        CancellationToken ct)
    {
        var result = await Sender.Send(new IssueCardCommand(id, body?.Note), ct);
        if (result.IsFailure) return Problem(result.Error!);
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    public sealed record UpdateReaderBody(string FullName, string Email, string? Phone, string? PhotoUrl);
    public sealed record CardNoteBody(string? Note);
}
