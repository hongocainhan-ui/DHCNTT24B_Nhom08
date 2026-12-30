namespace UniLib.Application.Common.Interfaces;

public sealed record CardPrintModel(
    string CardNo,
    string ReaderCode,
    string FullName,
    string Email,
    string? Phone,
    string? PhotoUrl,
    DateOnly IssuedAt,
    DateOnly ExpiresAt,
    string StatusLabel,
    byte[] QrPngBytes);

/// <summary>Xuất file PDF thẻ bạn đọc để in tại quầy (Infrastructure cài đặt bằng QuestPDF).</summary>
public interface ICardPrinter
{
    byte[] PrintPdf(CardPrintModel model);
}
