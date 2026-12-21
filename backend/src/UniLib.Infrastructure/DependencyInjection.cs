using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniLib.Application.Common.Interfaces;
using UniLib.Infrastructure.Persistence;
using UniLib.Infrastructure.Security;
using UniLib.Infrastructure.Services;

namespace UniLib.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // ----- CSDL -----
        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // ----- Dịch vụ dùng chung -----
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<SystemDateTimeProvider>();
        services.AddSingleton<IDateTimeProvider>(sp => sp.GetRequiredService<SystemDateTimeProvider>());
        services.AddSingleton<IClockSimulator>(sp => sp.GetRequiredService<SystemDateTimeProvider>());
        services.AddScoped<ISystemConfigProvider, SystemConfigProvider>();
        services.AddScoped<IRowLockService, RowLockService>();

        // ----- Bảo mật: token QR có chữ ký HMAC (BR-42). Khóa đọc từ mục "Qr" của cấu hình. -----
        services.AddOptions<QrOptions>().BindConfiguration(QrOptions.SectionName);
        services.AddSingleton<IQrTokenService, HmacQrTokenService>();

        // ----- Hangfire: tác vụ chạy ngầm, lưu trong schema "hangfire" của cùng CSDL -----
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(
                options => options.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions { SchemaName = "hangfire", PrepareSchemaIfNecessary = true }));
        services.AddHangfireServer();

        return services;
    }
}
