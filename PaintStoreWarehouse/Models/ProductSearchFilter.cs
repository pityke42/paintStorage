namespace PaintStoreWarehouse.Models;

public class ProductSearchFilter
{
    public string? ProductName { get; set; }
    public string? ProductType { get; set; }
    public string? Color { get; set; }

    public bool HasActiveFilter =>
        !string.IsNullOrWhiteSpace(ProductName) ||
        !string.IsNullOrWhiteSpace(ProductType) ||
        !string.IsNullOrWhiteSpace(Color);
}
