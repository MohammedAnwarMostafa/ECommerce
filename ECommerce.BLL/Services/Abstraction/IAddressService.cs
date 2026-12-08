using ECommerce.BLL.DTOs.Address;

namespace ECommerce.BLL.Services.Abstraction;

public interface IAddressService
{
    Task<AddressDto> CreateAddressAsync(string userId, CreateAddressDto dto, CancellationToken cancellationToken = default);
    Task<AddressDto> UpdateAddressAsync(string userId, long addressId, UpdateAddressDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AddressDto>> GetMyAddressesAsync(string userId, CancellationToken cancellationToken = default);
    Task<AddressDto> GetAddressByIdAsync(string userId, long addressId, CancellationToken cancellationToken = default);
    Task DeleteAddressAsync(string userId, long addressId, CancellationToken cancellationToken = default);
    Task SetDefaultAddressAsync(string userId, long addressId, CancellationToken cancellationToken = default);
}
