using ECommerce.BLL.DTOs.Order;
using FluentValidation;

namespace ECommerce.BLL.Validators.Checkout;

public class CheckoutValidator : AbstractValidator<CheckoutRequestDto>
{
    public CheckoutValidator()
    {
        RuleFor(x => x.AddressId).GreaterThan(0);
        RuleFor(x => x.CustomerNotes).MaximumLength(500).When(x => x.CustomerNotes != null);
    }
}
