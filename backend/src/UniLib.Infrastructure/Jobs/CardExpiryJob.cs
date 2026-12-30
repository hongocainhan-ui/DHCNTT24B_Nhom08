using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using UniLib.Application.Common.Interfaces;
using UniLib.Domain.Enums;
using UniLib.Infrastructure.Persistence;

namespace UniLib.Infrastructure.Jobs;

/// <summary>
/// Job chạy hằng ngày lúc 00:30 (spec mục 13, BR-46):
/// Chuyển mọi thẻ Active có expires_at &lt; hôm nay sang Expired và ghi lịch sử card_events.
/// Lấy ngày qua IDateTimeProvider để test được với đồng hồ giả lập.
/// </summary>
public sealed class CardExpiryJob(
    AppDbContext db,
    IDateTimeProvider clock,
    ILogger<CardExpiryJob> logger)
{
    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        var today = clock.Today;
        var expiredCards = await db.LibraryCards
            .Where(c => c.Status == CardStatus.Active && c.ExpiresAt < today)
            .ToListAsync(cancellationToken);

        var count = 0;
        foreach (var card in expiredCards)
        {
            var ev = card.ExpireIfPastDue(today, "CardExpiryJob: thẻ quá hạn");
            if (ev is null) continue;
            db.CardEvents.Add(ev);
            count++;
        }

        if (count > 0)
            await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("CardExpiryJob hoàn tất ngày {Today}: đã chuyển {Count} thẻ sang Hết hạn.", today, count);
        return count;
    }
}
