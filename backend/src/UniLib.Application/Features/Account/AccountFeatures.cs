using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Application.Features.Auth;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Account;

public sealed record MeDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    AccountStatus AccountStatus,
    string? ReaderCode,
    string? StaffCode,
    string? Phone,
    string? PhotoUrl,
    int HoldingBooks,
    int MaxBooks,
    decimal UnpaidFineTotal);

public sealed record StaffCreatedDto(
    Guid Id,
    string Email,
    string FullName,
    string StaffCode,
    string Role);

// ===== GET /me =====

public sealed record GetMeQuery : IQuery<MeDto>;

internal sealed class GetMeQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ISystemConfigProvider configs)
    : IQueryHandler<GetMeQuery, MeDto>
{
    public async Task<Result<MeDto>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Error.Unauthorized("Vui lòng đăng nhập.");

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Error.NotFound("Không tìm thấy tài khoản hiện tại.");

        var role = UserRoleHelper.GetRole(user);
        var maxBooks = await configs.GetIntAsync(ConfigKeys.MaxBooksPerReader, cancellationToken);

        var holding = 0;
        decimal unpaidFine = 0;
        string? readerCode = null;
        string? staffCode = null;
        string? phone = null;
        string? photoUrl = null;

        if (user is Reader reader)
        {
            readerCode = reader.ReaderCode;
            phone = reader.Phone;
            photoUrl = reader.PhotoUrl;
            holding = await db.LoanItems.AsNoTracking().CountAsync(li =>
                li.LoanRequest.ReaderId == reader.Id &&
                li.ReturnDate == null &&
                (li.LoanRequest.Status == LoanStatus.Borrowing || li.LoanRequest.Status == LoanStatus.Reserved),
                cancellationToken);
            unpaidFine = await db.Fines.AsNoTracking()
                .Where(f => f.ReaderId == reader.Id && !f.IsPaid)
                .SumAsync(f => (decimal?)f.Amount, cancellationToken) ?? 0m;
        }
        else if (user is Staff staff)
        {
            staffCode = staff.StaffCode;
        }

        return new MeDto(
            user.Id, user.Email, user.FullName, role, user.AccountStatus,
            readerCode, staffCode, phone, photoUrl, holding, maxBooks, unpaidFine);
    }
}

// ===== PUT /me/password =====

public sealed record ChangeMyPasswordCommand(string CurrentPassword, string NewPassword) : ICommand;

internal sealed class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
{
    public ChangeMyPasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Vui lòng nhập mật khẩu hiện tại.");
        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu mới.")
            .MinimumLength(6).WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự.")
            .NotEqual(x => x.CurrentPassword).WithMessage("Mật khẩu mới phải khác mật khẩu hiện tại.");
    }
}

internal sealed class ChangeMyPasswordCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher)
    : ICommandHandler<ChangeMyPasswordCommand>
{
    public async Task<Result> Handle(ChangeMyPasswordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Error.Unauthorized("Vui lòng đăng nhập.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Error.NotFound("Không tìm thấy tài khoản.");

        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            return Error.BusinessRule("BR-01", "Mật khẩu hiện tại không đúng.", "Đổi mật khẩu thất bại");

        user.ChangePassword(passwordHasher.Hash(request.NewPassword));
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ===== POST /users/staff (BR-01: chỉ Admin tạo tài khoản thủ thư) =====

public sealed record CreateStaffCommand(
    string Email,
    string FullName,
    string StaffCode,
    string Password) : ICommand<StaffCreatedDto>;

internal sealed class CreateStaffCommandValidator : AbstractValidator<CreateStaffCommand>
{
    public CreateStaffCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.StaffCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự.");
    }
}

internal sealed class CreateStaffCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher)
    : ICommandHandler<CreateStaffCommand, StaffCreatedDto>
{
    public async Task<Result<StaffCreatedDto>> Handle(CreateStaffCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var staffCode = request.StaffCode.Trim().ToUpperInvariant();

        if (await db.Users.AnyAsync(u => u.Email.ToLower() == email, cancellationToken))
            return Error.Conflict($"Email '{email}' đã được sử dụng.");

        if (await db.Staffs.AnyAsync(s => s.StaffCode.ToUpper() == staffCode, cancellationToken))
            return Error.Conflict($"Mã nhân viên '{staffCode}' đã tồn tại.");

        var librarian = new Librarian
        {
            Email = email,
            FullName = request.FullName.Trim(),
            StaffCode = staffCode,
            PasswordHash = passwordHasher.Hash(request.Password),
            AccountStatus = AccountStatus.Active,
        };

        db.Users.Add(librarian);
        await db.SaveChangesAsync(cancellationToken);

        return new StaffCreatedDto(librarian.Id, librarian.Email, librarian.FullName, librarian.StaffCode, "Librarian");
    }
}
