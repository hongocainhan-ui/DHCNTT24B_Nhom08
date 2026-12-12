using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;

namespace UniLib.Infrastructure.Persistence;

/// <summary>
/// Cài đặt <see cref="IRowLockService"/> bằng <c>SELECT ... FOR UPDATE</c> của PostgreSQL.
/// Chạy lệnh SELECT chỉ để lấy khóa; dữ liệu đọc lại bằng EF Core sau đó nên luôn là bản mới nhất.
/// </summary>
public sealed class RowLockService(AppDbContext db) : IRowLockService
{
    public async Task LockReaderAsync(Guid readerId, CancellationToken cancellationToken = default)
    {
        EnsureTransaction();
        await db.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM users WHERE id = {readerId} FOR UPDATE", cancellationToken);
    }

    public async Task LockCopiesByBarcodeAsync(IReadOnlyCollection<string> barcodes, CancellationToken cancellationToken = default)
    {
        EnsureTransaction();
        var array = barcodes.ToArray();
        await db.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM book_copies WHERE barcode = ANY({array}) ORDER BY barcode FOR UPDATE", cancellationToken);
    }

    public async Task LockCopiesByIdAsync(IReadOnlyCollection<Guid> copyIds, CancellationToken cancellationToken = default)
    {
        EnsureTransaction();
        var array = copyIds.ToArray();
        await db.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM book_copies WHERE id = ANY({array}) ORDER BY id FOR UPDATE", cancellationToken);
    }

    public async Task<Guid?> LockAvailableCopyAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        EnsureTransaction();
        var ids = await db.Database.SqlQuery<Guid>(
                $"""
                 SELECT id AS "Value" FROM book_copies
                 WHERE book_id = {bookId} AND status = 'Available'
                 ORDER BY barcode LIMIT 1
                 FOR UPDATE SKIP LOCKED
                 """)
            .ToListAsync(cancellationToken);
        return ids.Count == 0 ? null : ids[0];
    }

    public async Task LockNamedAsync(string name, CancellationToken cancellationToken = default)
    {
        EnsureTransaction();
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtext({name}))", cancellationToken);
    }

    private void EnsureTransaction()
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Khóa dòng chỉ dùng được bên trong transaction (gọi từ Command).");
    }
}
