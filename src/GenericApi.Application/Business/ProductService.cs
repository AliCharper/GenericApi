using GenericApi.Application.Abstractions;
using GenericApi.Application.Exceptions;
using GenericApi.Application.Mapping;
using GenericApi.Application.Metadata;
using GenericApi.Application.Services;
using GenericApi.Domain.Entities;

namespace GenericApi.Application.Business;

/// <summary>
/// Business example 1 — rules on top of the generic CRUD, by overriding hooks only:
///   • a product's category must exist
///   • a product cannot be priced below its cost
///   • a product with pending orders cannot be deactivated
///   • a product that has orders cannot be deleted
/// </summary>
public sealed class ProductService(
    IRepository<Product> products,
    IRepository<Category> categories,
    IRepository<OrderItem> orderItems,
    IUnitOfWork unitOfWork,
    EntityRegistry registry,
    EntityMapper mapper)
    : GenericService<Product>(products, unitOfWork, registry, mapper)
{
    protected override Task BeforeCreateAsync(Product product, CancellationToken ct)
        => CheckAsync(product, ct);

    protected override async Task BeforeUpdateAsync(Product product, Product original, CancellationToken ct)
    {
        await CheckAsync(product, ct);

        if (original.IsActive && !product.IsActive
            && await orderItems.AnyAsync(i => i.ProductId == product.Id && i.Order!.Status == OrderStatus.Pending, ct))
        {
            throw new BusinessRuleException($"'{product.Name}' has pending orders and cannot be deactivated.");
        }
    }

    protected override async Task BeforeDeleteAsync(Product product, CancellationToken ct)
    {
        if (await orderItems.AnyAsync(i => i.ProductId == product.Id, ct))
            throw new BusinessRuleException($"'{product.Name}' has orders and cannot be deleted. Deactivate it instead.");
    }

    private async Task CheckAsync(Product product, CancellationToken ct)
    {
        if (!await categories.AnyAsync(c => c.Id == product.CategoryId, ct))
            throw new ValidationException("categoryId", $"Category {product.CategoryId} does not exist.");

        if (product.Price < product.CostPrice)
            throw new BusinessRuleException($"Price ({product.Price}) cannot be below cost price ({product.CostPrice}).");
    }
}
