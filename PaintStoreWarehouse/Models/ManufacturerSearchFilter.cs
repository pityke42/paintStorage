namespace PaintStoreWarehouse.Models;

public class ManufacturerSearchFilter
{
    public string? Name { get; set; }
    public string? Country { get; set; }
    public string? ContactPerson { get; set; }
    public string? Email { get; set; }

    public bool HasActiveFilter =>
        !string.IsNullOrWhiteSpace(Name) ||
        !string.IsNullOrWhiteSpace(Country) ||
        !string.IsNullOrWhiteSpace(ContactPerson) ||
        !string.IsNullOrWhiteSpace(Email);
}
