using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Fines;

/// <summary>
/// Strategy pattern cho các loại tiền phạt khi trả sách (đề bài R5).
/// Mỗi loại phạt là một lớp riêng; thêm loại mới không phải sửa <see cref="FineCalculator"/> (O trong SOLID).
/// </summary>
public interface IFineStrategy
{
    /// <summary>Trả về khoản phạt, hoặc null nếu cuốn sách này không bị phạt theo loại này.</summary>
    /// <param name="item">Cuốn đang được trả (cần nạp LoanRequest).</param>
    /// <param name="copy">Bản sao vật lý (cần nạp Book để biết giá bìa).</param>
    /// <param name="condition">Tình trạng sách khi nhận lại.</param>
    /// <param name="returnDate">Ngày trả (hoặc hôm nay nếu chỉ tính phạt dự kiến).</param>
    Fine? Calculate(LoanItem item, BookCopy copy, CopyCondition condition, DateOnly returnDate);
}
