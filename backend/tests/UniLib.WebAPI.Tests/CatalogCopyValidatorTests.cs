using UniLib.Application.Features.Catalog;
using UniLib.Domain.Enums;

namespace UniLib.WebAPI.Tests;

public class CatalogCopyValidatorTests
{
    private readonly UpdateBookCopyCommandValidator _validator = new();

    [Fact]
    public void KhongTruongNaoSua_BaoLoi()
    {
        var result = _validator.Validate(new UpdateBookCopyCommand(Guid.NewGuid(), null, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.ErrorMessage.Contains("trường cần cập nhật", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ChiDoiTrangThai_HopLe()
    {
        var result = _validator.Validate(
            new UpdateBookCopyCommand(Guid.NewGuid(), CopyStatus.Available, null, null));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ChiDoiKe_HopLe()
    {
        var result = _validator.Validate(
            new UpdateBookCopyCommand(Guid.NewGuid(), null, null, Guid.NewGuid()));

        Assert.True(result.IsValid);
    }
}
