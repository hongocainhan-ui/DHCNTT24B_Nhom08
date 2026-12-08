namespace UniLib.Application.Common.Exceptions;

/// <summary>Đã đăng nhập nhưng không đủ quyền. API trả về 403.</summary>
public class ForbiddenAccessException(string message = "Bạn không có quyền thực hiện thao tác này.") : Exception(message);
