using UniLib.Application.Common.Interfaces;
using UniLib.Domain.Entities;
using UniLib.Domain.ValueObjects;

namespace UniLib.Application.Features.Circulation;

/// <summary>
/// Nối Domain mượn / trả / phạt với bảng system_configs của tuần 1.
/// Handler checkout / return gọi <c>await configs.GetLoanPolicyAsync(ct)</c> rồi truyền con số vào Domain:
/// <c>reader.CanBorrow(..., policy.MaxBooksPerReader)</c>, <c>FineCalculator.FromPolicy(policy)</c>.
/// </summary>
public static class LoanPolicyExtensions
{
    public static async Task<LoanPolicy> GetLoanPolicyAsync(this ISystemConfigProvider configs,
        CancellationToken cancellationToken = default) =>
        new(
            MaxBooksPerReader: await configs.GetIntAsync(ConfigKeys.MaxBooksPerReader, cancellationToken),
            LoanDays: await configs.GetIntAsync(ConfigKeys.LoanDays, cancellationToken),
            LateFeePerDay: await configs.GetDecimalAsync(ConfigKeys.LateFeePerDay, cancellationToken),
            DamageMinorRate: await configs.GetDecimalAsync(ConfigKeys.DamageMinorRate, cancellationToken),
            DamageHeavyRate: await configs.GetDecimalAsync(ConfigKeys.DamageHeavyRate, cancellationToken),
            RenewDays: await configs.GetIntAsync(ConfigKeys.RenewDays, cancellationToken),
            MaxRenewals: await configs.GetIntAsync(ConfigKeys.MaxRenewals, cancellationToken),
            CancelWindowHours: await configs.GetIntAsync(ConfigKeys.CancelWindowHours, cancellationToken),
            PickupGraceHours: await configs.GetIntAsync(ConfigKeys.PickupGraceHours, cancellationToken));
}
