using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Infrastructure.Persistence;

namespace UniLib.Infrastructure.Services;

/// <summary>Đọc giá trị trong bảng system_configs, vd. GetIntAsync(ConfigKeys.MaxBooksPerReader) = 5.</summary>
public sealed class SystemConfigProvider(AppDbContext db) : ISystemConfigProvider
{
    public async Task<int> GetIntAsync(string key, CancellationToken cancellationToken = default) =>
        int.Parse(await GetRawAsync(key, cancellationToken), CultureInfo.InvariantCulture);

    public async Task<decimal> GetDecimalAsync(string key, CancellationToken cancellationToken = default) =>
        decimal.Parse(await GetRawAsync(key, cancellationToken), CultureInfo.InvariantCulture);

    private async Task<string> GetRawAsync(string key, CancellationToken cancellationToken)
    {
        var value = await db.SystemConfigs.AsNoTracking()
            .Where(c => c.Key == key)
            .Select(c => c.Value)
            .FirstOrDefaultAsync(cancellationToken);

        return value ?? throw new InvalidOperationException($"Thiếu cấu hình '{key}' trong bảng system_configs.");
    }
}
