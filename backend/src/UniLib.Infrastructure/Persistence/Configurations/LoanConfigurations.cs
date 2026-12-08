using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniLib.Domain.Entities;

namespace UniLib.Infrastructure.Persistence.Configurations;

public class LoanRequestConfiguration : IEntityTypeConfiguration<LoanRequest>
{
    public void Configure(EntityTypeBuilder<LoanRequest> b)
    {
        b.ToTable("loan_requests");
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => new { x.ReaderId, x.Status });

        b.HasOne(x => x.Reader).WithMany(r => r.LoanRequests)
            .HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Card).WithMany()
            .HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LoanItemConfiguration : IEntityTypeConfiguration<LoanItem>
{
    public void Configure(EntityTypeBuilder<LoanItem> b)
    {
        b.ToTable("loan_items", t =>
            t.HasCheckConstraint("ck_loan_items_renewal_count", "renewal_count BETWEEN 0 AND 2"));

        // Tìm nhanh các cuốn chưa trả theo hạn (quá hạn, nhắc hạn).
        b.HasIndex(x => x.DueDate).HasFilter("return_date IS NULL");
        b.HasIndex(x => x.BookCopyId);

        b.HasOne(x => x.LoanRequest).WithMany(r => r.Items)
            .HasForeignKey(x => x.LoanRequestId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.BookCopy).WithMany(c => c.LoanItems)
            .HasForeignKey(x => x.BookCopyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ReceivedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class FineConfiguration : IEntityTypeConfiguration<Fine>
{
    public void Configure(EntityTypeBuilder<Fine> b)
    {
        b.ToTable("fines", t =>
        {
            t.HasCheckConstraint("ck_fines_amount", "amount > 0");
            t.HasCheckConstraint("ck_fines_overdue_days", "overdue_days >= 0");
        });

        b.HasIndex(x => new { x.ReaderId, x.IsPaid });

        b.HasOne(x => x.LoanItem).WithMany(i => i.Fines)
            .HasForeignKey(x => x.LoanItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Reader).WithMany(r => r.Fines)
            .HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.CollectedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SystemConfigConfiguration : IEntityTypeConfiguration<SystemConfig>
{
    // Thời điểm cố định để dữ liệu HasData không đổi giữa các lần tạo migration.
    private static readonly DateTime SeedTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<SystemConfig> b)
    {
        b.ToTable("system_configs");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(50);
        b.Property(x => x.Value).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(255);

        b.HasData(
            Cfg(ConfigKeys.MaxBooksPerReader, "5", "Số cuốn tối đa một bạn đọc được giữ cùng lúc (BR-21)"),
            Cfg(ConfigKeys.LoanDays, "14", "Số ngày được mượn (BR-23)"),
            Cfg(ConfigKeys.LateFeePerDay, "1000", "Tiền phạt trễ mỗi ngày mỗi cuốn, VNĐ (BR-31)"),
            Cfg(ConfigKeys.CardValidMonths, "12", "Thời hạn thẻ bạn đọc, tháng (BR-40)"),
            Cfg(ConfigKeys.CardExpiryWarnDays, "7", "Nhắc trước khi thẻ hết hạn, ngày (BR-46)"),
            Cfg(ConfigKeys.RenewDays, "7", "Số ngày cộng thêm mỗi lần gia hạn sách (BR-50)"),
            Cfg(ConfigKeys.MaxRenewals, "2", "Số lần gia hạn tối đa mỗi cuốn (BR-50)"),
            Cfg(ConfigKeys.CancelWindowHours, "3", "Thời gian bạn đọc được tự hủy đặt mượn, giờ (BR-24)"),
            Cfg(ConfigKeys.PickupGraceHours, "24", "Thời gian giữ sách sau ngày hẹn nhận, giờ (BR-25)"),
            Cfg(ConfigKeys.DamageMinorRate, "0.5", "Tỷ lệ bồi thường sách hư nhẹ (BR-32)"),
            Cfg(ConfigKeys.DamageHeavyRate, "1.0", "Tỷ lệ bồi thường sách hư nặng / mất (BR-32)"));
    }

    private static SystemConfig Cfg(string key, string value, string description) => new()
    {
        Key = key, Value = value, Description = description, CreatedAt = SeedTime, UpdatedAt = SeedTime,
    };
}
