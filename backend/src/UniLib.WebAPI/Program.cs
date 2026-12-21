using System.Text.Json.Serialization;
using Hangfire;
using UniLib.Application;
using UniLib.Application.Common.Interfaces;
using UniLib.Infrastructure;
using UniLib.Infrastructure.Jobs;
using UniLib.Infrastructure.Persistence;
using UniLib.WebAPI.Infrastructure;

const string FrontendCorsPolicy = "Frontend";

var builder = WebApplication.CreateBuilder(args);

// Khóa bí mật QR (BR-42) lấy từ user-secrets, không commit lên GitHub. Chạy trên máy mà chưa đặt khóa
// thì dùng tạm một khóa cố định chỉ cho Development, để cả nhóm clone về là chạy được ngay.
if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration["Qr:SecretKey"]))
    builder.Configuration["Qr:SecretKey"] = "dev-only-unilib-qr-secret-key-KHONG-DUNG-THAT-0001";

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default trong cấu hình.");

// ----- Các tầng -----
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

// ----- Web API -----
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddRouting(o => o.LowercaseUrls = true); // /api/v1/dev/clock thay vì /api/v1/Dev/clock
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// Lỗi → ProblemDetails có mã (code) và traceId.
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    ctx.ProblemDetails.Instance ??= $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
    ctx.ProblemDetails.Extensions.TryAdd("traceId", ctx.HttpContext.TraceIdentifier);
    ApiProblems.EnsureCodeAndTitle(ctx.ProblemDetails);
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Tài liệu API: /openapi/v1.json, giao diện Swagger tại /swagger.
builder.Services.AddOpenApi(o =>
{
    // Development: thêm ô "X-Dev-User" vào mọi API trên Swagger để thử với vai trò bạn đọc / thủ thư
    // khi chưa có đăng nhập JWT (xem CurrentUser).
    if (builder.Environment.IsDevelopment())
        o.AddOperationTransformer((operation, _, _) =>
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new Microsoft.OpenApi.OpenApiParameter
            {
                Name = CurrentUser.DevHeader,
                In = Microsoft.OpenApi.ParameterLocation.Header,
                Required = false,
                Description = "Chỉ khi chạy trên máy: đăng nhập giả bằng mã bạn đọc / nhân viên, vd. SV001, TT001",
                Schema = new Microsoft.OpenApi.OpenApiSchema { Type = Microsoft.OpenApi.JsonSchemaType.String },
            });
            return Task.CompletedTask;
        });
});

// CORS cho front end React (Vite chạy ở http://localhost:5173).
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(FrontendCorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "UniLib API v1");
        o.DocumentTitle = "UniLib API";
    });
    // Bảng điều khiển Hangfire: /hangfire (mặc định chỉ mở được từ máy chạy API).
    app.UseHangfireDashboard("/hangfire");

    // Tự tạo bảng + dữ liệu mẫu khi chạy trên máy.
    await app.Services.InitialiseDatabaseAsync();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors(FrontendCorsPolicy);
app.UseAuthorization();
app.MapControllers();

RecurringJobs.Register(app.Services.GetRequiredService<IRecurringJobManager>());

app.Run();
