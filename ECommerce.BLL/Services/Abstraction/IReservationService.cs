using ECommerce.BLL.DTOs.Reservation;

namespace ECommerce.BLL.Services.Abstraction;

public interface IReservationService
{
    Task<ReservationDto> CreateReservationAsync(
        string userId,
        IReadOnlyList<ReservationItemDto> items,
        CancellationToken cancellationToken = default);
    Task<ReservationDto> GetReservationAsync(long reservationId, string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReservationDto>> GetActiveReservationsAsync(string userId, CancellationToken cancellationToken = default);
    Task ReleaseReservationAsync(long reservationId, string userId, CancellationToken cancellationToken = default);
    Task<int> ExpireReservationsAsync(CancellationToken cancellationToken = default);
}
