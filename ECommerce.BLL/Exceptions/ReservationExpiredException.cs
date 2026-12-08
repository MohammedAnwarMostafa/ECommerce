namespace ECommerce.BLL.Exceptions;

public class ReservationExpiredException : AppException
{
    public ReservationExpiredException(string message) : base(message, 409)
    {
    }
}
