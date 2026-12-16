using GenericApi.Application.Abstractions;
using GenericApi.Application.Exceptions;
using GenericApi.Application.Mapping;
using GenericApi.Application.Metadata;
using GenericApi.Application.Services;
using GenericApi.Domain.Entities;

namespace GenericApi.Application.Business;

/// <summary>
/// Business example 2 — hooks plus operations that are not CRUD (<see cref="ConfirmAsync"/>, <see cref="CancelAsync"/>).
/// Receiving, validating and saving the nested items is generic; only these rules are written here:
///   • a product appears on an order once
///   • placing an order reserves stock and fixes each line's price at that moment
///   • only pending orders can be changed; changing the items re-reserves stock
///   • confirming is one-way; cancelling returns the stock
///   • a confirmed order cannot be deleted
/// Stock and order are saved by one SaveChanges, so they can never disagree.
/// </summary>
public sealed class OrderService(
    IRepository<Order> orders,
    IRepository<Product> products,
    IUnitOfWork unitOfWork,
    EntityRegistry registry,
    EntityMapper mapper)
    : GenericService<Order>(orders, unitOfWork, registry, mapper)
{
    protected override Task BeforeCreateAsync(Order order, CancellationToken ct)
    {
        order.Status = OrderStatus.Pending;
        return ReserveAsync(order, ct);
    }

    protected override async Task BeforeUpdateAsync(Order order, Order original, CancellationToken ct)
    {
        EnsurePending(original, "changed");

        // Put back what the order held before, then take what it holds now.
        await ReleaseAsync(original, ct);
        await ReserveAsync(order, ct);
    }

    protected override async Task BeforeDeleteAsync(Order order, CancellationToken ct)
    {
        if (order.Status == OrderStatus.Confirmed)
            throw new BusinessRuleException("A confirmed order cannot be deleted. Cancel it instead.");

        if (order.Status == OrderStatus.Pending)
            await ReleaseAsync(order, ct);
    }

    [Action]
    public async Task<Order> ConfirmAsync(int id, CancellationToken ct = default)
    {
        var order = await GetAsync(id, ct);
        EnsurePending(order, "confirmed");

        order.Status = OrderStatus.Confirmed;
        await UnitOfWork.SaveChangesAsync(ct);
        return order;
    }

    [Action]
    public async Task<Order> CancelAsync(int id, CancellationToken ct = default)
    {
        var order = await GetAsync(id, ct);
        if (order.Status == OrderStatus.Cancelled)
            throw new BusinessRuleException("The order is already cancelled.");

        await ReleaseAsync(order, ct);
        order.Status = OrderStatus.Cancelled;
        await UnitOfWork.SaveChangesAsync(ct);
        return order;
    }

    /// <summary>Takes every line out of stock, prices new lines and recalculates the totals.</summary>
    private async Task ReserveAsync(Order order, CancellationToken ct)
    {
        var repeated = order.Items.GroupBy(i => i.ProductId).FirstOrDefault(g => g.Count() > 1);
        if (repeated is not null)
            throw new BusinessRuleException($"Product {repeated.Key} is on the order more than once. Use one line with the total quantity.");

        for (var i = 0; i < order.Items.Count; i++)
        {
            var item = order.Items[i];
            var product = await products.GetByIdAsync(item.ProductId, ct)
                ?? throw new ValidationException($"items[{i}].productId", $"Product {item.ProductId} does not exist.");

            if (item.Id == 0) // a new line: check availability and fix its price now
            {
                if (!product.IsActive)
                    throw new BusinessRuleException($"'{product.Name}' is not available for sale.");
                item.UnitPrice = product.Price;
            }

            if (item.Quantity > product.Stock)
                throw new BusinessRuleException($"Only {product.Stock} of '{product.Name}' left in stock.");

            product.Stock -= item.Quantity;
            item.LineTotal = item.UnitPrice * item.Quantity;
        }

        order.TotalPrice = order.Items.Sum(i => i.LineTotal);
    }

    /// <summary>Puts every line of the order back in stock.</summary>
    private async Task ReleaseAsync(Order order, CancellationToken ct)
    {
        foreach (var item in order.Items)
        {
            var product = await products.GetByIdAsync(item.ProductId, ct)
                ?? throw new NotFoundException(nameof(Product), item.ProductId);
            product.Stock += item.Quantity;
        }
    }

    private static void EnsurePending(Order order, string action)
    {
        if (order.Status != OrderStatus.Pending)
            throw new BusinessRuleException($"A {order.Status.ToString().ToLowerInvariant()} order cannot be {action}.");
    }
}
