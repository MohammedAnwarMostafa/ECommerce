namespace ECommerce.BLL.Exceptions;

public class UnauthorizedResourceException : AppException
{
    public UnauthorizedResourceException(string message) : base(message, 403)
    {
    }
}
