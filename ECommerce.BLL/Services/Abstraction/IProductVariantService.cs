using ECommerce.BLL.DTOs.Product;

namespace ECommerce.BLL.Services.Abstraction;

public interface IProductVariantService
{
    Task<ProductVariantDto> CreateVariantAsync(CreateProductVariantDto dto, CancellationToken cancellationToken = default);
    Task<ProductVariantDto> UpdateVariantAsync(int id, UpdateProductVariantDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductVariantDto>> GetVariantsByProductAsync(int productId, CancellationToken cancellationToken = default);
    Task<ProductVariantDto> GetVariantDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task ActivateVariantAsync(int id, CancellationToken cancellationToken = default);
    Task DeactivateVariantAsync(int id, CancellationToken cancellationToken = default);
}
