namespace UniLib.Application.Common.Results;

/// <summary>
/// Kết quả của một use case: thành công, hoặc thất bại kèm <see cref="Error"/>.
/// Handler trả về Result; controller đổi Result thành HTTP response (200 hoặc ProblemDetails).
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess == (error is not null))
            throw new ArgumentException("Result thành công thì không có lỗi, thất bại thì phải có lỗi.", nameof(error));
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }

    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>Kết quả có kèm giá trị khi thành công.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, bool isSuccess, Error? error) : base(isSuccess, error) => _value = value;

    /// <summary>Giá trị khi thành công. Đọc khi thất bại sẽ ném lỗi — luôn kiểm tra IsSuccess trước.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Không đọc được Value của Result thất bại.");

    public static Result<T> Success(T value) => new(value, true, null);
    public new static Result<T> Failure(Error error) => new(default, false, error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}
