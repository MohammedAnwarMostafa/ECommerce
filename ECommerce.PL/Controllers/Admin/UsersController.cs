using ECommerce.BLL.DTOs.Auth;
using ECommerce.BLL.Results;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/users")]
[Authorize(Policy = AuthorizationExtensions.ManageUsers)]
[EnableRateLimiting(RateLimitingExtensions.AdminApiPolicy)]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>Gets a paginated list of user profiles.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<UserProfileDto>>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _userService.GetUsersAsync(page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<UserProfileDto>>.Ok(result));
    }

    /// <summary>Gets a user profile by its identifier.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetById(string id, CancellationToken cancellationToken)
    {
        var user = await _userService.GetProfileAsync(id, cancellationToken);
        return Ok(ApiResponse<UserProfileDto>.Ok(user));
    }

    /// <summary>Activates a user account.</summary>
    [HttpPatch("{id}/activate")]
    public async Task<IActionResult> Activate(string id, CancellationToken cancellationToken)
    {
        await _userService.SetUserActiveStatusAsync(id, true, cancellationToken);
        return NoContent();
    }

    /// <summary>Deactivates a user account.</summary>
    [HttpPatch("{id}/deactivate")]
    public async Task<IActionResult> Deactivate(string id, CancellationToken cancellationToken)
    {
        await _userService.SetUserActiveStatusAsync(id, false, cancellationToken);
        return NoContent();
    }
}
