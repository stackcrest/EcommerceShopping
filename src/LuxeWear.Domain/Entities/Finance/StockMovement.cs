using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Finance;

public class StockMovement : BaseEntity
{
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public Guid? WarehouseId { get; set; }
    public int Quantity { get; set; }
    public StockMovementType Type { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }

    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
    public Warehouse? Warehouse { get; set; }
}
