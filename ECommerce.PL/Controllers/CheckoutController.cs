using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.DTOs.Reservation;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers;

[ApiController]
[Route("api/v1/checkout")]
[Authorize(Policy = AuthorizationExtensions.AccessCustomerResources)]
[EnableRateLimiting(RateLimitingExtensions.CheckoutPolicy)]
public class CheckoutController : ControllerBase
{
    private readonly ICheckoutService _checkoutService;
    private readonly IReservationService _reservationService;

    public CheckoutController(ICheckoutService checkoutService, IReservationService reservationService)
    {
        _checkoutService = checkoutService;
        _reservationService = reservationService;
    }

    /// <summary>Starts checkout and temporarily reserves the requested stock.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CheckoutResponseDto>>> Checkout(
        [FromBody] CheckoutRequestDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var response = await _checkoutService.CheckoutAsync(userId, dto, cancellationToken);
        return Ok(ApiResponse<CheckoutResponseDto>.Ok(response, "Stock reserved for 10 minutes."));
    }

    /// <summary>Gets a checkout reservation belonging to the authenticated customer.</summary>
    [HttpGet("reservations/{id:long}")]
    public async Task<ActionResult<ApiResponse<ReservationDto>>> GetReservation(long id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var reservation = await _reservationService.GetReservationAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<ReservationDto>.Ok(reservation));
    }
}
