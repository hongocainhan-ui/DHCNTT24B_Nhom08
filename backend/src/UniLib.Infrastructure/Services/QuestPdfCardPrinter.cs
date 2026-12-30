using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using UniLib.Application.Common.Interfaces;

namespace UniLib.Infrastructure.Services;

/// <summary>Xuất file PDF thẻ bạn đọc (kích thước thẻ ISO ID-1 ngang: 85.6 × 54 mm) bằng QuestPDF.</summary>
public sealed class QuestPdfCardPrinter : ICardPrinter
{
    static QuestPdfCardPrinter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] PrintPdf(CardPrintModel model)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(85.6f, 54f, Unit.Millimetre);
                page.Margin(4, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontSize(7).FontColor(Colors.Grey.Darken4));

                page.Content().Border(0.75f).BorderColor(Colors.Indigo.Medium).Padding(4).Column(col =>
                {
                    col.Item().Row(header =>
                    {
                        header.RelativeItem().Column(left =>
                        {
                            left.Item().Text("THƯ VIỆN UNILIB").Bold().FontSize(9).FontColor(Colors.Indigo.Darken2);
                            left.Item().Text("THẺ BẠN ĐỌC ĐIỆN TỬ").FontSize(6).FontColor(Colors.Grey.Darken1);
                        });
                        header.AutoItem().AlignRight().Text(model.StatusLabel).Bold().FontSize(6.5f)
                            .FontColor(Colors.Indigo.Darken1);
                    });

                    col.Item().PaddingVertical(2).LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);

                    col.Item().Row(body =>
                    {
                        body.RelativeItem().Column(info =>
                        {
                            info.Spacing(1.5f);
                            info.Item().Text(model.FullName).Bold().FontSize(9);
                            info.Item().Text($"Mã bạn đọc: {model.ReaderCode}");
                            info.Item().Text($"Số thẻ: {model.CardNo}").Bold();
                            info.Item().Text($"Email: {model.Email}").FontSize(6);
                            if (!string.IsNullOrWhiteSpace(model.Phone))
                                info.Item().Text($"SĐT: {model.Phone}").FontSize(6);
                            info.Item().PaddingTop(2).Text($"Cấp ngày: {model.IssuedAt:dd/MM/yyyy}").FontSize(6);
                            info.Item().Text($"Hết hạn: {model.ExpiresAt:dd/MM/yyyy}").Bold().FontSize(6.5f)
                                .FontColor(Colors.Red.Darken2);
                        });

                        body.ConstantItem(26, Unit.Millimetre).AlignMiddle().AlignRight()
                            .Image(model.QrPngBytes).FitArea();
                    });
                });
            });
        });

        return document.GeneratePdf();
    }
}
