using QRCoder;
using UniLib.Application.Common.Interfaces;

namespace UniLib.Infrastructure.Services;

public sealed class QrCoderImageGenerator : IQrImageGenerator
{
    public byte[] GeneratePng(string payload, int pixelsPerModule = 10)
    {
        if (string.IsNullOrWhiteSpace(payload))
            throw new ArgumentException("Nội dung QR không được để trống.", nameof(payload));

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(data);
        return qrCode.GetGraphic(pixelsPerModule);
    }
}
