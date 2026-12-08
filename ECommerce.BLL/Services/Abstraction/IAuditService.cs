namespace ECommerce.BLL.Services.Abstraction;

public interface IAuditService
{
    Task LogAsync(
        string? userId,
        string action,
        string entityName,
        string? entityId = null,
        string? oldValues = null,
        string? newValues = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}
