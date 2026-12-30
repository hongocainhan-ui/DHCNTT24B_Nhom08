namespace UniLib.Application.Common.Interfaces;

/// <summary>
/// Khóa dòng trong PostgreSQL (<c>SELECT ... FOR UPDATE</c>) để 2 quầy thao tác cùng lúc không vượt hạn mức 5 cuốn
/// hay cho mượn trùng một bản sao (spec mục 10, "Chống mượn trùng").
/// Chỉ có tác dụng bên trong transaction — gọi từ Command (TransactionBehavior đã mở transaction).
/// Khóa tự nhả khi COMMIT / ROLLBACK. Luôn khóa theo thứ tự: bạn đọc → bản sao, để tránh deadlock.
/// </summary>
public interface IRowLockService
{
    /// <summary>Khóa dòng bạn đọc: mọi giao dịch mượn của cùng bạn đọc phải xếp hàng.</summary>
    Task LockReaderAsync(Guid readerId, CancellationToken cancellationToken = default);

    /// <summary>Khóa các bản sao theo mã vạch (sắp theo mã vạch để không deadlock).</summary>
    Task LockCopiesByBarcodeAsync(IReadOnlyCollection<string> barcodes, CancellationToken cancellationToken = default);

    /// <summary>Khóa các bản sao theo id.</summary>
    Task LockCopiesByIdAsync(IReadOnlyCollection<Guid> copyIds, CancellationToken cancellationToken = default);

    /// <summary>Lấy và khóa một bản sao đang Sẵn sàng của đầu sách (bỏ qua bản đang bị quầy khác khóa).</summary>
    Task<Guid?> LockAvailableCopyAsync(Guid bookId, CancellationToken cancellationToken = default);

    /// <summary>Khóa theo tên (pg_advisory_xact_lock), vd. khi sinh số phiếu LN-2026-000123 không bị trùng.</summary>
    Task LockNamedAsync(string name, CancellationToken cancellationToken = default);
}
