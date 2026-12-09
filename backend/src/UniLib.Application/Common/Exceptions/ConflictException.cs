namespace UniLib.Application.Common.Exceptions;

/// <summary>Dữ liệu bị trùng (email, mã sách, ISBN…). API trả về 409.</summary>
public class ConflictException(string message) : Exception(message);
