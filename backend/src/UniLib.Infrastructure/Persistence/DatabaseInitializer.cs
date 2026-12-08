using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniLib.Infrastructure.Persistence.Seed;

namespace UniLib.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>Áp dụng migration còn thiếu rồi nạp dữ liệu mẫu (nếu CSDL còn trống). Chỉ gọi ở Development.</summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(ct);
        await DbSeeder.SeedAsync(db, ct);
    }
}
