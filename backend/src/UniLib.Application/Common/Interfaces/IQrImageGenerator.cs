namespace UniLib.Application.Common.Interfaces;

/// <summary>Sinh ảnh QR PNG từ chuỗi token (Infrastructure cài đặt bằng QRCoder).</summary>
public interface IQrImageGenerator
{
    byte[] GeneratePng(string payload, int pixelsPerModule = 10);
}
