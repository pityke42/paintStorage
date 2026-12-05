namespace PaintStoreWarehouse.Models;

public class PaintProduct
{
    public int ProductId { get; set; }
    public int ManufacturerId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ProductType { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public decimal PackageLiters { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal NetPrice { get; set; }
    public decimal GrossPrice { get; set; }
    public int StockQuantity { get; set; }
}
