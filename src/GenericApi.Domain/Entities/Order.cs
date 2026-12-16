using System.ComponentModel.DataAnnotations;
using GenericApi.Domain.Common;

namespace GenericApi.Domain.Entities;

public enum OrderStatus
{
    Pending,
    Confirmed,
    Cancelled,
}

public class Order : BaseEntity
{
    [Required, MaxLength(200), Filterable, Searchable]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Sent and returned inside the order as <c>"items": [ ... ]</c>.</summary>
    [Children]
    [MinLength(1, ErrorMessage = "An order needs at least one item.")]
    public List<OrderItem> Items { get; set; } = [];

    // Computed by OrderService; clients can only read them.
    [Api(ApiIn.Response), Sortable]
    public decimal TotalPrice { get; set; }

    [Api(ApiIn.Response), Filterable]
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
}

/// <summary>A line of an order. Owned by <see cref="Order"/>, so it has no endpoints of its own.</summary>
public class OrderItem : BaseEntity
{
    public int OrderId { get; set; }

    public Order? Order { get; set; }

    /// <summary>Chosen when the line is added; a line cannot move to another product.</summary>
    [Api(ApiIn.Create | ApiIn.Response)]
    public int ProductId { get; set; }

    [Include]
    public Product? Product { get; set; }

    [Range(1, 10_000)]
    public int Quantity { get; set; }

    // Computed by OrderService.
    [Api(ApiIn.Response)]
    public decimal UnitPrice { get; set; }

    [Api(ApiIn.Response)]
    public decimal LineTotal { get; set; }
}
