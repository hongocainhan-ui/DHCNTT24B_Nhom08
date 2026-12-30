using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Results;
using UniLib.Application.Features.Circulation;
using UniLib.Domain.Enums;

namespace UniLib.WebAPI.Controllers;

// Phần mượn / trả / phạt của Ái Nhân (đề bài R1, R2, R4, R5).
// TODO khi Kim Ngân bật JWT: thêm [Authorize(Roles = "Librarian,Admin")] cho API thủ thư,
// [Authorize(Roles = "Reader")] cho API bạn đọc. Hiện chưa có đăng nhập nên chưa gắn.

/// <summary>Quầy mượn / quầy trả của thủ thư.</summary>
public sealed class CirculationController : ApiControllerBase
{
    /// <summary>Quét QR thẻ ở quầy mượn → bạn đọc, "đang giữ x/5", còn mượn được không (kèm lý do).</summary>
    [HttpPost("scan-card")]
    public async Task<ActionResult<ReaderBorrowStatusDto>> ScanCard(ScanCardQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    /// <summary>Mượn tại quầy: QR thẻ + danh sách mã vạch. Vượt 5 cuốn → 422 BR-21.</summary>
    [HttpPost("checkout")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<CheckoutResultDto>> Checkout(CheckoutCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(LoansController.GetById), "Loans", new { id = result.Value.LoanId }, result.Value)
            : Problem(result.Error!);
    }

    /// <summary>Quầy trả: quét mã vạch → người mượn, hạn trả, số ngày trễ, phạt dự kiến.</summary>
    [HttpGet("lookup")]
    public async Task<ActionResult<LookupLoanItemDto>> Lookup([FromQuery] string barcode, CancellationToken ct) =>
        FromResult(await Sender.Send(new LookupLoanItemQuery(barcode), ct));
}

/// <summary>Từng cuốn trong phiếu mượn: trả sách, gia hạn.</summary>
[Route("api/v1/loan-items")]
public sealed class LoanItemsController(ICurrentUser currentUser) : ApiControllerBase
{
    /// <summary>Xác nhận trả sách; trễ hạn / hư / mất thì tạo khoản phạt Chưa nộp.</summary>
    [HttpPost("{id:guid}/return")]
    public async Task<ActionResult<ReturnResultDto>> Return(Guid id, ReturnRequest body, CancellationToken ct) =>
        FromResult(await Sender.Send(new ReturnLoanItemCommand(id, body.Condition), ct));

    /// <summary>(Nên có) Bạn đọc tự gia hạn +7 ngày, tối đa 2 lần (BR-50, BR-51).</summary>
    [HttpPost("{id:guid}/renew")]
    public async Task<ActionResult<LoanItemDto>> Renew(Guid id, CancellationToken ct) =>
        currentUser.UserId is { } readerId
            ? FromResult(await Sender.Send(new RenewLoanItemCommand(id, readerId), ct))
            : Unauthorized();

    public sealed record ReturnRequest(CopyCondition Condition = CopyCondition.Good);
}

/// <summary>Phiếu mượn: danh sách / quá hạn, chi tiết, đặt mượn trực tuyến.</summary>
public sealed class LoansController(ICurrentUser currentUser) : ApiControllerBase
{
    /// <summary>Danh sách phiếu mượn; <c>overdue=true</c> để lấy phiếu có sách quá hạn.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<LoanSummaryDto>>> GetList(
        [FromQuery] LoanStatus? status, [FromQuery] bool? overdue, [FromQuery] string? q,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        FromResult(await Sender.Send(new GetLoansQuery(status, overdue, q) { Page = page, PageSize = pageSize }, ct));

    /// <summary>Chi tiết phiếu mượn. Bạn đọc chỉ xem được phiếu của mình.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LoanDetailDto>> GetById(Guid id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetLoanQuery(id, currentUser.Role == "Reader" ? currentUser.UserId : null), ct));

    /// <summary>(Nên có) Bạn đọc đặt mượn trên web; sách được giữ đến hết ngày hẹn + 24 giờ.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<LoanDetailDto>> Reserve(ReserveRequest body, CancellationToken ct)
    {
        if (currentUser.UserId is not { } readerId) return Unauthorized();
        var result = await Sender.Send(new ReserveLoanCommand(readerId, body.BookIds, body.PickupDate), ct);
        return CreatedFromResult(result, nameof(GetById), v => new { id = v.Id });
    }

    /// <summary>(Nên có) Bạn đọc tự hủy phiếu đặt trong 3 giờ.</summary>
    [HttpPatch("{id:guid}/cancel")]
    public async Task<ActionResult<LoanDetailDto>> Cancel(Guid id, CancellationToken ct) =>
        currentUser.UserId is { } readerId
            ? FromResult(await Sender.Send(new CancelLoanCommand(id, readerId), ct))
            : Unauthorized();

    /// <summary>(Nên có) Thủ thư giao sách đặt trước: quét QR thẻ của người đặt.</summary>
    [HttpPost("{id:guid}/handover")]
    public async Task<ActionResult<LoanDetailDto>> Handover(Guid id, HandoverRequest body, CancellationToken ct) =>
        FromResult(await Sender.Send(new HandoverLoanCommand(id, body.QrToken), ct));

    public sealed record ReserveRequest(IReadOnlyList<Guid> BookIds, DateOnly? PickupDate);
    public sealed record HandoverRequest(string QrToken);
}

/// <summary>Khoản phạt (thủ thư).</summary>
public sealed class FinesController : ApiControllerBase
{
    /// <summary>Danh sách khoản phạt; lọc theo đã nộp / chưa nộp, tìm theo bạn đọc, số phiếu, mã vạch.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<FineDto>>> GetList(
        [FromQuery] bool? isPaid, [FromQuery] string? q,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        FromResult(await Sender.Send(new GetFinesQuery(isPaid, q) { Page = page, PageSize = pageSize }, ct));

    /// <summary>Thủ thư bấm "Đã thu" (BR-34).</summary>
    [HttpPost("{id:guid}/pay")]
    public async Task<ActionResult<FineDto>> Pay(Guid id, CancellationToken ct) =>
        FromResult(await Sender.Send(new PayFineCommand(id), ct));
}

/// <summary>Trang của bạn đọc: sách đang mượn, lịch sử, tiền phạt.</summary>
[Route("api/v1/me")]
public sealed class MyLoansController(ICurrentUser currentUser) : ApiControllerBase
{
    /// <summary>Lịch sử phiếu mượn của tôi.</summary>
    [HttpGet("loans")]
    public async Task<ActionResult<PagedResult<LoanDetailDto>>> GetLoans(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        currentUser.UserId is { } id
            ? FromResult(await Sender.Send(new GetMyLoansQuery(id) { Page = page, PageSize = pageSize }, ct))
            : Unauthorized();

    /// <summary>Sách đang mượn / đang giữ chỗ: hạn trả, còn mấy ngày, trễ, có gia hạn được không.</summary>
    [HttpGet("loan-items/active")]
    public async Task<ActionResult<MyActiveItemsDto>> GetActiveItems(CancellationToken ct) =>
        currentUser.UserId is { } id
            ? FromResult(await Sender.Send(new GetMyActiveItemsQuery(id), ct))
            : Unauthorized();

    /// <summary>Tiền phạt của tôi (chưa nộp xếp trước).</summary>
    [HttpGet("fines")]
    public async Task<ActionResult<MyFinesDto>> GetFines(CancellationToken ct) =>
        currentUser.UserId is { } id
            ? FromResult(await Sender.Send(new GetMyFinesQuery(id), ct))
            : Unauthorized();
}
