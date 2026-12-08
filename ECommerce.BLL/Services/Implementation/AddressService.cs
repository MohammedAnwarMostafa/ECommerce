using AutoMapper;
using ECommerce.BLL.DTOs.Address;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Repositories.Abstraction;

namespace ECommerce.BLL.Services.Implementation;

public class AddressService : IAddressService
{
    private readonly IAddressRepository _addressRepository;
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public AddressService(IAddressRepository addressRepository, AppDbContext context, IMapper mapper)
    {
        _addressRepository = addressRepository;
        _context = context;
        _mapper = mapper;
    }

    public async Task<AddressDto> CreateAddressAsync(string userId, CreateAddressDto dto, CancellationToken cancellationToken = default)
    {
        var address = _mapper.Map<Address>(dto);
        address.UserId = userId;
        address.CreatedAt = DateTime.UtcNow;

        if (dto.IsDefault)
        {
            var existingDefault = await _addressRepository.GetDefaultAddressAsync(userId, cancellationToken);
            if (existingDefault is not null)
            {
                // Clear previous default before inserting new default
                await _addressRepository.SetDefaultAsync(userId, 0, cancellationToken);
            }
        }

        await _addressRepository.AddAsync(address, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<AddressDto>(address);
    }

    public async Task<AddressDto> UpdateAddressAsync(string userId, long addressId, UpdateAddressDto dto, CancellationToken cancellationToken = default)
    {
        var existing = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
            ?? throw new NotFoundException($"Address {addressId} was not found.");

        if (existing.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to modify this address.");
        }

        if (dto.IsDefault && !existing.IsDefault)
        {
            await _addressRepository.SetDefaultAsync(userId, 0, cancellationToken);
        }

        var updated = new Address
        {
            Id = existing.Id,
            UserId = userId,
            FullName = dto.FullName,
            PhoneNumber = dto.PhoneNumber,
            Country = dto.Country,
            City = dto.City,
            District = dto.District,
            Street = dto.Street,
            BuildingNumber = dto.BuildingNumber,
            ApartmentNumber = dto.ApartmentNumber,
            PostalCode = dto.PostalCode,
            AdditionalInfo = dto.AdditionalInfo,
            IsDefault = dto.IsDefault,
            CreatedAt = existing.CreatedAt
        };

        await _addressRepository.UpdateAsync(updated, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<AddressDto>(updated);
    }

    public async Task<IReadOnlyList<AddressDto>> GetMyAddressesAsync(string userId, CancellationToken cancellationToken = default)
    {
        var addresses = await _addressRepository.GetByUserIdAsync(userId, cancellationToken);
        return _mapper.Map<IReadOnlyList<AddressDto>>(addresses);
    }

    public async Task<AddressDto> GetAddressByIdAsync(string userId, long addressId, CancellationToken cancellationToken = default)
    {
        var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
            ?? throw new NotFoundException($"Address {addressId} was not found.");

        if (address.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to access this address.");
        }

        return _mapper.Map<AddressDto>(address);
    }

    public async Task DeleteAddressAsync(string userId, long addressId, CancellationToken cancellationToken = default)
    {
        var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
            ?? throw new NotFoundException($"Address {addressId} was not found.");

        if (address.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to delete this address.");
        }

        await _addressRepository.DeleteAsync(address, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SetDefaultAddressAsync(string userId, long addressId, CancellationToken cancellationToken = default)
    {
        var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
            ?? throw new NotFoundException($"Address {addressId} was not found.");

        if (address.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to modify this address.");
        }

        await _addressRepository.SetDefaultAsync(userId, addressId, cancellationToken);
    }
}
