using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniLib.Domain.Entities;

namespace UniLib.Infrastructure.Persistence.Configurations;

public class LibraryCardConfiguration : IEntityTypeConfiguration<LibraryCard>
{
    public void Configure(EntityTypeBuilder<LibraryCard> b)
    {
        b.ToTable("library_cards", t =>
            t.HasCheckConstraint("ck_library_cards_expires_after_issued", "expires_at > issued_at"));

        b.Property(x => x.CardNo).HasMaxLength(20).IsRequired();
        b.Property(x => x.LockReason).HasMaxLength(255);
        b.HasIndex(x => x.CardNo).IsUnique();
        // BR-40: mỗi bạn đọc tối đa 1 thẻ chưa hủy.
        b.HasIndex(x => x.ReaderId).IsUnique().HasFilter("status <> 'Revoked'");

        b.HasOne(x => x.Reader).WithMany(r => r.Cards)
            .HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CardEventConfiguration : IEntityTypeConfiguration<CardEvent>
{
    public void Configure(EntityTypeBuilder<CardEvent> b)
    {
        b.ToTable("card_events");
        b.Property(x => x.Note).HasMaxLength(500);
        b.HasIndex(x => x.CardId);
        b.HasOne(x => x.Card).WithMany(c => c.Events)
            .HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}
