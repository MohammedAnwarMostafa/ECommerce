using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Results;

namespace ECommerce.BLL.Services.Abstraction;

public interface IProductService
{
    Task<ProductDetailsDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default);
    Task<ProductDetailsDto> UpdateProductAsync(int id, UpdateProductDto dto, CancellationToken cancellationToken = default);
    Task<ProductDetailsDto> GetProductByIdAsync(int id, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<ProductDetailsDto> GetProductBySlugAsync(string slug, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<PagedResult<ProductListDto>> GetProductsAsync(ProductFilterDto filter, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task ActivateProductAsync(int id, CancellationToken cancellationToken = default);
    Task DeactivateProductAsync(int id, CancellationToken cancellationToken = default);
}
