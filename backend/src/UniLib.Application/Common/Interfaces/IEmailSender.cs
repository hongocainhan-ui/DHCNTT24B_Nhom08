namespace UniLib.Application.Common.Interfaces;

/// <summary>Gửi email qua SMTP (Infrastructure cài đặt; ở Development có thể ghi log nếu chưa cấu hình SMTP).</summary>
public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
