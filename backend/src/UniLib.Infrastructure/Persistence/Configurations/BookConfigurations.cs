using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniLib.Domain.Entities;

namespace UniLib.Infrastructure.Persistence.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> b)
    {
        b.ToTable("books", t =>
        {
            t.HasCheckConstraint("ck_books_cover_price", "cover_price >= 0");
            t.HasCheckConstraint("ck_books_qty",
                "total_qty >= 0 AND available_qty >= 0 AND borrowed_qty >= 0 AND withdrawn_qty >= 0");
        });

        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Title).HasMaxLength(255).IsRequired();
        b.Property(x => x.Isbn).HasMaxLength(20);
        b.Property(x => x.CoverUrl).HasMaxLength(500);
        b.Property(x => x.Description).HasMaxLength(4000);

        b.HasIndex(x => x.Code).IsUnique();
        // ISBN không bắt buộc, nhưng có thì không được trùng (BR-11).
        b.HasIndex(x => x.Isbn).IsUnique().HasFilter("isbn IS NOT NULL");
        b.HasIndex(x => x.Title);

        b.HasOne(x => x.Category).WithMany(c => c.Books)
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Publisher).WithMany(p => p.Books)
            .HasForeignKey(x => x.PublisherId).OnDelete(DeleteBehavior.SetNull);

        // Bảng nối book_authors (book_id, author_id).
        b.HasMany(x => x.Authors).WithMany(a => a.Books)
            .UsingEntity<Dictionary<string, object>>(
                "book_authors",
                r => r.HasOne<Author>().WithMany().HasForeignKey("AuthorId").OnDelete(DeleteBehavior.Restrict),
                l => l.HasOne<Book>().WithMany().HasForeignKey("BookId").OnDelete(DeleteBehavior.Cascade),
                j => j.HasKey("BookId", "AuthorId"));
    }
}

public class BookCopyConfiguration : IEntityTypeConfiguration<BookCopy>
{
    public void Configure(EntityTypeBuilder<BookCopy> b)
    {
        b.ToTable("book_copies");
        b.Property(x => x.Barcode).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.Barcode).IsUnique();
        b.HasIndex(x => new { x.BookId, x.Status });

        b.HasOne(x => x.Book).WithMany(bk => bk.Copies)
            .HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Shelf).WithMany(s => s.Copies)
            .HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class StockReceiptConfiguration : IEntityTypeConfiguration<StockReceipt>
{
    public void Configure(EntityTypeBuilder<StockReceipt> b)
    {
        b.ToTable("stock_receipts");
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Note).HasMaxLength(500);
        b.HasIndex(x => x.Code).IsUnique();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockReceiptItemConfiguration : IEntityTypeConfiguration<StockReceiptItem>
{
    public void Configure(EntityTypeBuilder<StockReceiptItem> b)
    {
        b.ToTable("stock_receipt_items");
        b.Property(x => x.Reason).HasMaxLength(255);
        b.HasIndex(x => new { x.ReceiptId, x.BookCopyId }).IsUnique();

        b.HasOne(x => x.Receipt).WithMany(r => r.Items)
            .HasForeignKey(x => x.ReceiptId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.BookCopy).WithMany()
            .HasForeignKey(x => x.BookCopyId).OnDelete(DeleteBehavior.Restrict);
    }
}
