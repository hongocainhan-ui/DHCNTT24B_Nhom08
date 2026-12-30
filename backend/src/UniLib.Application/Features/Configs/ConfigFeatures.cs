using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;

namespace UniLib.Application.Features.Configs;

public sealed record SystemConfigDto(string Key, string Value, string? Description, DateTime UpdatedAt);

public sealed record ConfigUpdateItem(string Key, string Value);

// ===== GET /configs =====

public sealed record GetConfigsQuery : IQuery<IReadOnlyList<SystemConfigDto>>;

internal sealed class GetConfigsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetConfigsQuery, IReadOnlyList<SystemConfigDto>>
{
    public async Task<Result<IReadOnlyList<SystemConfigDto>>> Handle(
        GetConfigsQuery request, CancellationToken cancellationToken)
    {
        var items = await db.SystemConfigs.AsNoTracking()
            .OrderBy(c => c.Key)
            .Select(c => new SystemConfigDto(c.Key, c.Value, c.Description, c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return items;
    }
}

// ===== PUT /configs =====

public sealed record UpdateConfigsCommand(IReadOnlyList<ConfigUpdateItem> Items) : ICommand<IReadOnlyList<SystemConfigDto>>;

internal sealed class UpdateConfigsCommandValidator : AbstractValidator<UpdateConfigsCommand>
{
    private static readonly HashSet<string> IntKeys =
    [
        ConfigKeys.MaxBooksPerReader,
        ConfigKeys.LoanDays,
        ConfigKeys.CardValidMonths,
        ConfigKeys.CardExpiryWarnDays,
        ConfigKeys.RenewDays,
        ConfigKeys.MaxRenewals,
        ConfigKeys.CancelWindowHours,
        ConfigKeys.PickupGraceHours,
    ];

    private static readonly HashSet<string> DecimalKeys =
    [
        ConfigKeys.LateFeePerDay,
        ConfigKeys.DamageMinorRate,
        ConfigKeys.DamageHeavyRate,
    ];

    public UpdateConfigsCommandValidator()
    {
        RuleFor(x => x.Items).NotEmpty().WithMessage("Danh sách cấu hình không được để trống.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Key).NotEmpty().WithMessage("Thiếu khóa cấu hình.");
            item.RuleFor(i => i.Value).NotEmpty().WithMessage("Giá trị cấu hình không được để trống.");
            item.RuleFor(i => i)
                .Must(BeValidValue)
                .WithMessage(i => $"Giá trị '{i.Value}' không hợp lệ cho cấu hình '{i.Key}'.");
        });
    }

    private static bool BeValidValue(ConfigUpdateItem item)
    {
        if (IntKeys.Contains(item.Key))
            return int.TryParse(item.Value, System.Globalization.CultureInfo.InvariantCulture, out var intVal) && intVal > 0;
        if (DecimalKeys.Contains(item.Key))
            return decimal.TryParse(item.Value, System.Globalization.CultureInfo.InvariantCulture, out var decVal) && decVal >= 0;
        return true;
    }
}

internal sealed class UpdateConfigsCommandHandler(IApplicationDbContext db)
    : ICommandHandler<UpdateConfigsCommand, IReadOnlyList<SystemConfigDto>>
{
    public async Task<Result<IReadOnlyList<SystemConfigDto>>> Handle(
        UpdateConfigsCommand request, CancellationToken cancellationToken)
    {
        var keys = request.Items.Select(i => i.Key.Trim()).Distinct().ToList();
        var existing = await db.SystemConfigs
            .Where(c => keys.Contains(c.Key))
            .ToDictionaryAsync(c => c.Key, cancellationToken);

        foreach (var item in request.Items)
        {
            var key = item.Key.Trim();
            if (!existing.TryGetValue(key, out var config))
                return Error.NotFound($"Không tìm thấy cấu hình có khóa '{key}'.");

            config.Value = item.Value.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);

        var updated = await db.SystemConfigs.AsNoTracking()
            .OrderBy(c => c.Key)
            .Select(c => new SystemConfigDto(c.Key, c.Value, c.Description, c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return updated;
    }
}
