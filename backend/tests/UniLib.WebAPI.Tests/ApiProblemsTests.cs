using FluentValidation;
using FluentValidation.Results;
using UniLib.Application.Common.Exceptions;
using UniLib.Application.Common.Results;
using UniLib.Domain.Exceptions;
using UniLib.WebAPI.Infrastructure;

namespace UniLib.WebAPI.Tests;

public class ApiProblemsTests
{
    [Fact]
    public void BusinessRuleException_Thanh422_KemMaBR()
    {
        var problem = ApiProblems.FromException(
            new BusinessRuleException("BR-21", "Chỉ được giữ tối đa 5 cuốn (đang giữ 4, thêm 2).", "Vượt quá hạn mức mượn"),
            includeDetails: false);

        Assert.Equal(422, problem.Status);
        Assert.Equal("Vượt quá hạn mức mượn", problem.Title);
        Assert.Equal("BR-21", problem.Extensions["code"]);
        Assert.Equal("Chỉ được giữ tối đa 5 cuốn (đang giữ 4, thêm 2).", problem.Detail);
    }

    [Theory]
    [InlineData(typeof(NotFoundException), 404, "NOT_FOUND")]
    [InlineData(typeof(ConflictException), 409, "CONFLICT")]
    [InlineData(typeof(ForbiddenAccessException), 403, "FORBIDDEN")]
    public void CacExceptionKhac_DungMaHttp(Type exceptionType, int status, string code)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, "thông báo")!;

        var problem = ApiProblems.FromException(exception, includeDetails: false);

        Assert.Equal(status, problem.Status);
        Assert.Equal(code, problem.Extensions["code"]);
    }

    [Fact]
    public void ValidationException_Thanh400_GomLoiTheoTruong()
    {
        var exception = new ValidationException([
            new ValidationFailure("OffsetDays", "Số ngày lệch không hợp lệ."),
            new ValidationFailure("Items[0].Barcode", "Thiếu mã vạch."),
        ]);

        var problem = ApiProblems.FromException(exception, includeDetails: false);

        Assert.Equal(400, problem.Status);
        var errors = Assert.IsType<Dictionary<string, string[]>>(problem.Extensions["errors"]);
        Assert.Equal(["Số ngày lệch không hợp lệ."], errors["offsetDays"]);
        Assert.Equal(["Thiếu mã vạch."], errors["items[0].barcode"]);
    }

    [Fact]
    public void LoiKhongLuongTruoc_Thanh500_AnChiTiet()
    {
        var problem = ApiProblems.FromException(new InvalidOperationException("bí mật nội bộ"), includeDetails: false);

        Assert.Equal(500, problem.Status);
        Assert.DoesNotContain("bí mật", problem.Detail);
    }

    [Fact]
    public void ErrorNghiepVu_KhongCoTieuDe_DungTieuDeMacDinh()
    {
        var problem = ApiProblems.FromError(Error.BusinessRule("BR-22", "Còn tiền phạt chưa nộp."));

        Assert.Equal(422, problem.Status);
        Assert.Equal("Vi phạm quy tắc nghiệp vụ", problem.Title);
        Assert.Equal("BR-22", problem.Extensions["code"]);
    }
}

public class EnsureCodeAndTitleTests
{
    [Fact]
    public void Loi404TuSinh_DuocThemMaVaTieuDeTiengViet()
    {
        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = 404, Title = "Not Found" };

        ApiProblems.EnsureCodeAndTitle(problem);

        Assert.Equal("Không tìm thấy", problem.Title);
        Assert.Equal("NOT_FOUND", problem.Extensions["code"]);
    }

    [Fact]
    public void LoiDaCoMa_GiuNguyen()
    {
        var problem = ApiProblems.FromException(
            new UniLib.Domain.Exceptions.BusinessRuleException("BR-21", "x", "Vượt quá hạn mức mượn"), false);

        ApiProblems.EnsureCodeAndTitle(problem);

        Assert.Equal("Vượt quá hạn mức mượn", problem.Title);
        Assert.Equal("BR-21", problem.Extensions["code"]);
    }
}
