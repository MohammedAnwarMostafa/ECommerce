using ECommerce.DAL.Entities;

namespace ECommerce.DAL.Repositories.Abstraction;

public interface IAddressRepository
{
    Task<Address?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Address>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<Address?> GetDefaultAddressAsync(string userId, CancellationToken cancellationToken = default);
    Task AddAsync(Address address, CancellationToken cancellationToken = default);
    Task UpdateAsync(Address address, CancellationToken cancellationToken = default);
    Task DeleteAsync(Address address, CancellationToken cancellationToken = default);
    Task SetDefaultAsync(string userId, long addressId, CancellationToken cancellationToken = default);
}
