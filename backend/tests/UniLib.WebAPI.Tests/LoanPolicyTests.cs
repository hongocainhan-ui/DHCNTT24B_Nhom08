using NSubstitute;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Features.Circulation;
using UniLib.Domain.Entities;

namespace UniLib.WebAPI.Tests;

/// <summary>Nạp LoanPolicy từ system_configs (nối Domain tuần 2 với cấu hình tuần 1).</summary>
public class LoanPolicyTests
{
    [Fact]
    public async Task GetLoanPolicyAsync_DocDungCacKhoaCauHinh()
    {
        var configs = Substitute.For<ISystemConfigProvider>();
        configs.GetIntAsync(ConfigKeys.MaxBooksPerReader, Arg.Any<CancellationToken>()).Returns(5);
        configs.GetIntAsync(ConfigKeys.LoanDays, Arg.Any<CancellationToken>()).Returns(14);
        configs.GetDecimalAsync(ConfigKeys.LateFeePerDay, Arg.Any<CancellationToken>()).Returns(1000m);
        configs.GetDecimalAsync(ConfigKeys.DamageMinorRate, Arg.Any<CancellationToken>()).Returns(0.5m);
        configs.GetDecimalAsync(ConfigKeys.DamageHeavyRate, Arg.Any<CancellationToken>()).Returns(1.0m);
        configs.GetIntAsync(ConfigKeys.RenewDays, Arg.Any<CancellationToken>()).Returns(7);
        configs.GetIntAsync(ConfigKeys.MaxRenewals, Arg.Any<CancellationToken>()).Returns(2);
        configs.GetIntAsync(ConfigKeys.CancelWindowHours, Arg.Any<CancellationToken>()).Returns(3);
        configs.GetIntAsync(ConfigKeys.PickupGraceHours, Arg.Any<CancellationToken>()).Returns(24);

        var policy = await configs.GetLoanPolicyAsync();

        Assert.Equal(Domain.ValueObjects.LoanPolicy.Default, policy);
    }
}
