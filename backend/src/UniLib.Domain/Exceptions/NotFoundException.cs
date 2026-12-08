namespace UniLib.Domain.Exceptions;

/// <summary>Không tìm thấy bản ghi. API trả về 404.</summary>
public class NotFoundException(string message) : Exception(message)
{
    public NotFoundException(string entityName, object key)
        : this($"Không tìm thấy {entityName} có mã '{key}'.") { }
}
