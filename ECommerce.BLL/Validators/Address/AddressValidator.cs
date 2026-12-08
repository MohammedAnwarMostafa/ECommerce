using ECommerce.BLL.DTOs.Address;
using FluentValidation;

namespace ECommerce.BLL.Validators.Address;

public class AddressValidator : AbstractValidator<CreateAddressDto>
{
    public AddressValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(100);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.District).MaximumLength(100).When(x => x.District != null);
        RuleFor(x => x.Street).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BuildingNumber).MaximumLength(50).When(x => x.BuildingNumber != null);
        RuleFor(x => x.ApartmentNumber).MaximumLength(50).When(x => x.ApartmentNumber != null);
        RuleFor(x => x.PostalCode).MaximumLength(20).When(x => x.PostalCode != null);
        RuleFor(x => x.AdditionalInfo).MaximumLength(500).When(x => x.AdditionalInfo != null);
    }
}
