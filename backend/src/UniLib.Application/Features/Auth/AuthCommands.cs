using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Auth;

public sealed record AuthUserDto(Guid Id, string Email, string FullName, string Role);

/// <summary>Khớp với field accessToken / refreshToken mà frontend/src/api/client.ts đọc khi silent refresh.</summary>
public sealed record AuthTokenDto(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    AuthUserDto User);

internal static class UserRoleHelper
{
    public static string GetRole(User user) => user switch
    {
        Admin => "Admin",
        Librarian => "Librarian",
        Reader => "Reader",
        _ => "Reader",
    };
}

// ===== POST /auth/login =====

public sealed record LoginCommand(string Email, string Password) : ICommand<AuthTokenDto>;

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Vui lòng nhập email.").EmailAddress().WithMessage("Email không hợp lệ.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Vui lòng nhập mật khẩu.");
    }
}

internal sealed class LoginCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    IDateTimeProvider clock)
    : ICommandHandler<LoginCommand, AuthTokenDto>
{
    public async Task<Result<AuthTokenDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email, cancellationToken);

        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
            return Error.Unauthorized("Email hoặc mật khẩu không đúng.");

        if (user.AccountStatus == AccountStatus.Disabled)
            return Error.Forbidden("Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ thủ thư.");

        var role = UserRoleHelper.GetRole(user);
        var accessToken = jwtTokenService.CreateAccessToken(user, role);
        var refreshToken = jwtTokenService.GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = jwtTokenService.HashToken(refreshToken),
            ExpiresAt = clock.UtcNow.AddDays(jwtTokenService.RefreshTokenDays),
        });
        await db.SaveChangesAsync(cancellationToken);

        return new AuthTokenDto(
            accessToken,
            refreshToken,
            jwtTokenService.AccessTokenMinutes * 60,
            new AuthUserDto(user.Id, user.Email, user.FullName, role));
    }
}

// ===== POST /auth/refresh =====

public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<AuthTokenDto>;

internal sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().WithMessage("Thiếu refresh token.");
    }
}

internal sealed class RefreshTokenCommandHandler(
    IApplicationDbContext db,
    IJwtTokenService jwtTokenService,
    IDateTimeProvider clock)
    : ICommandHandler<RefreshTokenCommand, AuthTokenDto>
{
    public async Task<Result<AuthTokenDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var hash = jwtTokenService.HashToken(request.RefreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || stored.RevokedAt is not null || stored.ExpiresAt <= clock.UtcNow)
            return Error.Unauthorized("Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == stored.UserId, cancellationToken);
        if (user is null || user.AccountStatus == AccountStatus.Disabled)
            return Error.Unauthorized("Tài khoản không hợp lệ hoặc đã bị vô hiệu hóa.");

        // Xoay vòng refresh token: thu hồi token cũ, cấp token mới.
        stored.RevokedAt = clock.UtcNow;
        var role = UserRoleHelper.GetRole(user);
        var newAccessToken = jwtTokenService.CreateAccessToken(user, role);
        var newRefreshToken = jwtTokenService.GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = jwtTokenService.HashToken(newRefreshToken),
            ExpiresAt = clock.UtcNow.AddDays(jwtTokenService.RefreshTokenDays),
        });
        await db.SaveChangesAsync(cancellationToken);

        return new AuthTokenDto(
            newAccessToken,
            newRefreshToken,
            jwtTokenService.AccessTokenMinutes * 60,
            new AuthUserDto(user.Id, user.Email, user.FullName, role));
    }
}

// ===== POST /auth/logout =====

public sealed record LogoutCommand(string? RefreshToken) : ICommand;

internal sealed class LogoutCommandHandler(
    IApplicationDbContext db,
    IJwtTokenService jwtTokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = jwtTokenService.HashToken(request.RefreshToken);
            var stored = await db.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null, cancellationToken);
            if (stored is not null) stored.RevokedAt = now;
        }
        else if (currentUser.UserId is { } userId)
        {
            var activeTokens = await db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var token in activeTokens) token.RevokedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ===== POST /auth/forgot-password (BR-03: link hết hạn sau 30 phút) =====

public sealed record ForgotPasswordCommand(string Email, string? ResetBaseUrl = null) : ICommand;

internal sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Vui lòng nhập email.").EmailAddress().WithMessage("Email không hợp lệ.");
    }
}

internal sealed class ForgotPasswordCommandHandler(
    IApplicationDbContext db,
    IJwtTokenService jwtTokenService,
    IEmailSender emailSender,
    IDateTimeProvider clock)
    : ICommandHandler<ForgotPasswordCommand>
{
    private const int ResetExpiryMinutes = 30;

    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email, cancellationToken);

        // Không tiết lộ email có tồn tại trong hệ thống hay không.
        if (user is null || user.AccountStatus == AccountStatus.Disabled)
            return Result.Success();

        var rawToken = jwtTokenService.GenerateRefreshToken();
        db.PasswordResets.Add(new PasswordReset
        {
            UserId = user.Id,
            TokenHash = jwtTokenService.HashToken(rawToken),
            ExpiresAt = clock.UtcNow.AddMinutes(ResetExpiryMinutes),
        });
        await db.SaveChangesAsync(cancellationToken);

        var baseUrl = string.IsNullOrWhiteSpace(request.ResetBaseUrl) ? "http://localhost:5173/reset" : request.ResetBaseUrl.TrimEnd('/');
        var link = $"{baseUrl}?token={Uri.EscapeDataString(rawToken)}";
        var html = $"""
            <p>Xin chào {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>
            <p>Bạn vừa yêu cầu đặt lại mật khẩu tài khoản UniLib. Vui lòng mở liên kết dưới đây trong vòng {ResetExpiryMinutes} phút:</p>
            <p><a href="{link}">Đặt lại mật khẩu</a></p>
            <p>Nếu bạn không thực hiện yêu cầu này, hãy bỏ qua email này.</p>
            """;

        await emailSender.SendAsync(user.Email, "[UniLib] Đặt lại mật khẩu", html, cancellationToken);
        return Result.Success();
    }
}

// ===== POST /auth/reset-password (BR-03) =====

public sealed record ResetPasswordCommand(string Token, string NewPassword) : ICommand;

internal sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("Thiếu mã đặt lại mật khẩu.");
        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu mới.")
            .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự.");
    }
}

internal sealed class ResetPasswordCommandHandler(
    IApplicationDbContext db,
    IJwtTokenService jwtTokenService,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock)
    : ICommandHandler<ResetPasswordCommand>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var hash = jwtTokenService.HashToken(request.Token);
        var reset = await db.PasswordResets.FirstOrDefaultAsync(r => r.TokenHash == hash, cancellationToken);

        if (reset is null || reset.UsedAt is not null || reset.ExpiresAt <= now)
            return Error.BusinessRule("BR-03", "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.", "Không thể đặt lại mật khẩu");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == reset.UserId, cancellationToken);
        if (user is null)
            return Error.NotFound("Không tìm thấy tài khoản.");

        user.ChangePassword(passwordHasher.Hash(request.NewPassword));
        reset.UsedAt = now;

        // Thu hồi toàn bộ refresh token cũ sau khi đổi mật khẩu.
        var activeTokens = await db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens) token.RevokedAt = now;

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
