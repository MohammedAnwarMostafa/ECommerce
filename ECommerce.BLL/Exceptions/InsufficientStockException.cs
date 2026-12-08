namespace ECommerce.BLL.Exceptions;

public class InsufficientStockException : AppException
{
    public InsufficientStockException(string message) : base(message, 409)
    {
    }
}
