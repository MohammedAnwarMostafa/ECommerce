using ECommerce.BLL.DTOs.Auth;
using ECommerce.BLL.Results;

namespace ECommerce.BLL.Services.Abstraction;

public interface IUserService
{
    Task<UserProfileDto> GetProfileAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateProfileAsync(string userId, UpdateProfileDto dto, CancellationToken cancellationToken = default);
    Task<PagedResult<UserProfileDto>> GetUsersAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task SetUserActiveStatusAsync(string userId, bool isActive, CancellationToken cancellationToken = default);
}
