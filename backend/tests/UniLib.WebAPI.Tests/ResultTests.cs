using UniLib.Application.Common.Results;

namespace UniLib.WebAPI.Tests;

public class ResultTests
{
    [Fact]
    public void Success_CoGiaTri_KhongCoLoi()
    {
        Result<int> result = 5;

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_DocValue_NemLoi()
    {
        Result<int> result = Error.BusinessRule("BR-21", "Chỉ được giữ tối đa 5 cuốn.");

        Assert.True(result.IsFailure);
        Assert.Equal("BR-21", result.Error!.Code);
        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Theory]
    [InlineData(134, 20, 7)]
    [InlineData(140, 20, 7)]
    [InlineData(0, 20, 0)]
    [InlineData(1, 20, 1)]
    public void PagedResult_TinhSoTrang(int totalItems, int pageSize, int expectedPages)
    {
        var page = new PagedResult<string>([], 1, pageSize, totalItems);

        Assert.Equal(expectedPages, page.TotalPages);
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(3, 500, 3, 100)]
    [InlineData(2, 20, 2, 20)]
    public void PageRequest_ChuanHoaThamSo(int page, int size, int expectedPage, int expectedSize)
    {
        var normalized = new PageRequest { Page = page, PageSize = size }.Normalize();

        Assert.Equal((expectedPage, expectedSize), normalized);
    }
}
