using ECommerce.BLL.DTOs.Order;
using FluentValidation;

namespace ECommerce.BLL.Validators.Order;

public class ConfirmOrderValidator : AbstractValidator<ConfirmOrderDto>
{
    public ConfirmOrderValidator()
    {
        RuleFor(x => x.ReservationId).GreaterThan(0);
        RuleFor(x => x.AddressId).GreaterThan(0);
        RuleFor(x => x.CustomerNotes).MaximumLength(500).When(x => x.CustomerNotes != null);
    }
}
