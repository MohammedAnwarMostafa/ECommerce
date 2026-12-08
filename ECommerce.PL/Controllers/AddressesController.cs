using ECommerce.BLL.DTOs.Address;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.PL.Controllers;

[ApiController]
[Route("api/v1/addresses")]
[Authorize(Policy = AuthorizationExtensions.AccessCustomerResources)]
public class AddressesController : ControllerBase
{
    private readonly IAddressService _addressService;

    public AddressesController(IAddressService addressService)
    {
        _addressService = addressService;
    }

    /// <summary>Gets all saved addresses belonging to the authenticated customer.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> GetMyAddresses(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var addresses = await _addressService.GetMyAddressesAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AddressDto>>.Ok(addresses));
    }

    /// <summary>Gets one saved address belonging to the authenticated customer.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> GetById(long id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var address = await _addressService.GetAddressByIdAsync(userId, id, cancellationToken);
        return Ok(ApiResponse<AddressDto>.Ok(address));
    }

    /// <summary>Creates a saved address for the authenticated customer.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<AddressDto>>> Create(
        [FromBody] CreateAddressDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var created = await _addressService.CreateAddressAsync(userId, dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<AddressDto>.Ok(created, "Address created."));
    }

    /// <summary>Updates a saved address belonging to the authenticated customer.</summary>
    [HttpPut("{id:long}")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> Update(
        long id,
        [FromBody] UpdateAddressDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var updated = await _addressService.UpdateAddressAsync(userId, id, dto, cancellationToken);
        return Ok(ApiResponse<AddressDto>.Ok(updated, "Address updated."));
    }

    /// <summary>Deletes a saved address belonging to the authenticated customer.</summary>
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        await _addressService.DeleteAddressAsync(userId, id, cancellationToken);
        return NoContent();
    }

    /// <summary>Sets one of the authenticated customer's addresses as the default.</summary>
    [HttpPatch("{id:long}/default")]
    public async Task<IActionResult> SetDefault(long id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        await _addressService.SetDefaultAddressAsync(userId, id, cancellationToken);
        return NoContent();
    }
}
