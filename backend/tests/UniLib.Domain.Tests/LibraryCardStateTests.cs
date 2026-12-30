using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

namespace UniLib.Domain.Tests;

public sealed class LibraryCardStateTests
{
    private static readonly DateOnly Today = new(2026, 12, 30);

    private static Reader CreateReader() => new()
    {
        ReaderCode = "SV001",
        FullName = "Nguyễn Văn An",
        Email = "sv001@unilib.local",
        PasswordHash = "hash",
    };

    [Fact]
    public void Issue_CreatesActiveCardWithOneYearExpiryAndIssueEvent()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000001", Today, validMonths: 12);

        Assert.Equal(CardStatus.Active, card.Status);
        Assert.Equal(Today.AddMonths(12), card.ExpiresAt);
        Assert.Equal(1, card.QrVersion);
        Assert.True(card.IsUsable(Today));
        Assert.Single(card.Events, e => e.Action == CardAction.Issue);
    }

    [Fact]
    public void Renew_ActiveCard_ExtendsFromExistingExpiry_Br44()
    {
        var issuedAt = Today.AddMonths(-2);
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000002", issuedAt, 12);
        var oldExpiry = card.ExpiresAt;

        var ev = card.Renew(12, Today);

        Assert.Equal(CardStatus.Active, card.Status);
        Assert.Equal(oldExpiry.AddMonths(12), card.ExpiresAt);
        Assert.Equal(CardAction.Renew, ev.Action);
        Assert.Equal(oldExpiry, ev.OldExpiresAt);
        Assert.Equal(card.ExpiresAt, ev.NewExpiresAt);
    }

    [Fact]
    public void Renew_ExpiredCard_ReactivatesAndExtendsFromToday_Br44()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000003", Today.AddMonths(-14), 12);
        var expireEvent = card.ExpireIfPastDue(Today);

        Assert.NotNull(expireEvent);
        Assert.Equal(CardStatus.Expired, card.Status);
        Assert.False(card.IsUsable(Today));

        card.Renew(12, Today);

        Assert.Equal(CardStatus.Active, card.Status);
        Assert.Equal(Today.AddMonths(12), card.ExpiresAt);
        Assert.True(card.IsUsable(Today));
    }

    [Fact]
    public void Reissue_IncrementsQrVersionWithoutChangingExpiry_Br45()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000004", Today, 12);
        var expiry = card.ExpiresAt;

        var ev = card.Reissue();

        Assert.Equal(2, card.QrVersion);
        Assert.Equal(expiry, card.ExpiresAt);
        Assert.Equal(CardAction.Reissue, ev.Action);
    }

    [Fact]
    public void LockAndUnlock_ReturnsToActiveWhenNotExpired()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000005", Today, 12);

        card.Lock("Báo mất thẻ");
        Assert.Equal(CardStatus.Locked, card.Status);
        Assert.Equal("Báo mất thẻ", card.LockReason);
        Assert.False(card.IsUsable(Today));

        card.Unlock(Today);
        Assert.Equal(CardStatus.Active, card.Status);
        Assert.Null(card.LockReason);
        Assert.True(card.IsUsable(Today));
    }

    [Fact]
    public void LockAndUnlock_ReturnsToExpiredWhenPastExpiry_Spec71()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000006", Today.AddMonths(-13), 12);
        card.Lock("Tạm khóa");

        card.Unlock(Today);

        Assert.Equal(CardStatus.Expired, card.Status);
        Assert.False(card.IsUsable(Today));
    }

    [Fact]
    public void LockedCard_AllowsReissue_BlocksRenew_Br44Br45()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000007", Today, 12);
        card.Lock("Lộ QR");

        card.Reissue();
        Assert.Equal(2, card.QrVersion);

        var ex = Assert.Throws<BusinessRuleException>(() => card.Renew(12, Today));
        Assert.Equal("BR-44", ex.Code);
    }

    [Fact]
    public void RevokedCard_BlocksRenewReissueUnlock_Br45()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000008", Today, 12);
        card.Revoke();

        Assert.Equal(CardStatus.Revoked, card.Status);
        Assert.False(card.IsUsable(Today));
        Assert.Equal("BR-45", Assert.Throws<BusinessRuleException>(() => card.Renew(12, Today)).Code);
        Assert.Equal("BR-45", Assert.Throws<BusinessRuleException>(() => card.Reissue()).Code);
        Assert.Equal("BR-45", Assert.Throws<BusinessRuleException>(() => card.Unlock(Today)).Code);
    }

    [Fact]
    public void ExpireIfPastDue_DoesNothingWhenStillValid_Br46()
    {
        var card = LibraryCard.Issue(CreateReader(), "LC-2026-000009", Today, 12);

        var ev = card.ExpireIfPastDue(card.ExpiresAt);

        Assert.Null(ev);
        Assert.Equal(CardStatus.Active, card.Status);
    }
}
