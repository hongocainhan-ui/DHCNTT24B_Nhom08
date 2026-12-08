using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using UniLib.Domain.Entities;

namespace UniLib.Application.Common.Interfaces;

/// <summary>
/// Repository + Unit of Work cho tầng Application (spec mục 9).
/// Handler chỉ biết interface này, không biết PostgreSQL; Infrastructure cài đặt bằng AppDbContext.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Reader> Readers { get; }
    DbSet<Staff> Staffs { get; }
    DbSet<LibraryCard> LibraryCards { get; }
    DbSet<CardEvent> CardEvents { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordReset> PasswordResets { get; }

    DbSet<Category> Categories { get; }
    DbSet<Publisher> Publishers { get; }
    DbSet<Author> Authors { get; }
    DbSet<Shelf> Shelves { get; }
    DbSet<Book> Books { get; }
    DbSet<BookCopy> BookCopies { get; }
    DbSet<StockReceipt> StockReceipts { get; }
    DbSet<StockReceiptItem> StockReceiptItems { get; }

    DbSet<LoanRequest> LoanRequests { get; }
    DbSet<LoanItem> LoanItems { get; }
    DbSet<Fine> Fines { get; }
    DbSet<SystemConfig> SystemConfigs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Có transaction đang mở không (để TransactionBehavior không mở lồng).</summary>
    bool HasActiveTransaction { get; }
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
