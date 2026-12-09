namespace UniLib.Application.Common.Interfaces;

/// <summary>Đọc các con số nghiệp vụ trong bảng system_configs (hạn mức 5 cuốn, phí 1.000đ…).</summary>
public interface ISystemConfigProvider
{
    Task<int> GetIntAsync(string key, CancellationToken cancellationToken = default);
    Task<decimal> GetDecimalAsync(string key, CancellationToken cancellationToken = default);
}
