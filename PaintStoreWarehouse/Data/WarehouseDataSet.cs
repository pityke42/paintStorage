using System;
using System.Data;

namespace PaintStoreWarehouse.Data;

public class WarehouseDataSet : DataSet
{
    public const string ManufacturersTableName = "Gyartok";
    public const string ProductsTableName = "FestekTermekek";
    public const string CombinedViewTableName = "OsszesAdat";
    public const string ManufacturerProductRelationName = "FK_FestekTermekek_Gyartok";

    public DataTable ManufacturersTable { get; }
    public DataTable ProductsTable { get; }
    public DataTable CombinedViewTable { get; }
    public DataRelation ManufacturerProductRelation { get; }

    public WarehouseDataSet()
        : base("FestekboltDataSet")
    {
        EnforceConstraints = true;

        ManufacturersTable = CreateManufacturersTable();
        ProductsTable = CreateProductsTable();
        CombinedViewTable = CreateCombinedViewTable();

        Tables.Add(ManufacturersTable);
        Tables.Add(ProductsTable);
        Tables.Add(CombinedViewTable);

        ManufacturerProductRelation = new DataRelation(
            ManufacturerProductRelationName,
            ManufacturersTable.Columns["GyartoId"]!,
            ProductsTable.Columns["GyartoId"]!,
            createConstraints: true);

        Relations.Add(ManufacturerProductRelation);

        if (ManufacturerProductRelation.ChildKeyConstraint is not null)
        {
            ManufacturerProductRelation.ChildKeyConstraint.DeleteRule = Rule.None;
            ManufacturerProductRelation.ChildKeyConstraint.UpdateRule = Rule.Cascade;
        }
    }

    public void ClearTablesSafely()
    {
        CombinedViewTable.Clear();
        ProductsTable.Clear();
        ManufacturersTable.Clear();
    }

    private static DataTable CreateManufacturersTable()
    {
        var table = new DataTable(ManufacturersTableName);

        var idColumn = new DataColumn("GyartoId", typeof(int)) { AllowDBNull = false };
        var nameColumn = new DataColumn("Nev", typeof(string)) { AllowDBNull = false, MaxLength = 100 };
        var countryColumn = new DataColumn("Orszag", typeof(string)) { AllowDBNull = false, MaxLength = 60 };
        var contactColumn = new DataColumn("Kapcsolattarto", typeof(string)) { AllowDBNull = true, MaxLength = 100 };
        var phoneColumn = new DataColumn("Telefonszam", typeof(string)) { AllowDBNull = false, MaxLength = 30 };
        var emailColumn = new DataColumn("Email", typeof(string)) { AllowDBNull = true, MaxLength = 120 };

        table.Columns.AddRange(new[] { idColumn, nameColumn, countryColumn, contactColumn, phoneColumn, emailColumn });
        table.PrimaryKey = new[] { idColumn };
        table.Constraints.Add(new UniqueConstraint("UQ_Gyartok_Nev", nameColumn));

        return table;
    }

    private static DataTable CreateProductsTable()
    {
        var table = new DataTable(ProductsTableName);

        var productIdColumn = new DataColumn("TermekId", typeof(int)) { AllowDBNull = false };
        var manufacturerIdColumn = new DataColumn("GyartoId", typeof(int)) { AllowDBNull = false };
        var skuColumn = new DataColumn("Cikkszam", typeof(string)) { AllowDBNull = false, MaxLength = 30 };
        var nameColumn = new DataColumn("TermekNev", typeof(string)) { AllowDBNull = false, MaxLength = 120 };
        var typeColumn = new DataColumn("TermekTipus", typeof(string)) { AllowDBNull = false, MaxLength = 50 };
        var colorColumn = new DataColumn("Szin", typeof(string)) { AllowDBNull = false, MaxLength = 50 };
        var packageColumn = new DataColumn("KiszerelesLiter", typeof(decimal)) { AllowDBNull = false };
        var purchaseColumn = new DataColumn("BeszerzesiAr", typeof(decimal)) { AllowDBNull = false };
        var netColumn = new DataColumn("NettoAr", typeof(decimal)) { AllowDBNull = false };
        var grossColumn = new DataColumn("BruttoAr", typeof(decimal)) { AllowDBNull = false };
        var stockColumn = new DataColumn("RaktarKeszletDb", typeof(int)) { AllowDBNull = false };

        table.Columns.AddRange(new[]
        {
            productIdColumn, manufacturerIdColumn, skuColumn, nameColumn, typeColumn,
            colorColumn, packageColumn, purchaseColumn, netColumn, grossColumn, stockColumn
        });

        table.PrimaryKey = new[] { productIdColumn };
        table.Constraints.Add(new UniqueConstraint("UQ_FestekTermekek_Cikkszam", skuColumn));

        return table;
    }

    private static DataTable CreateCombinedViewTable()
    {
        var table = new DataTable(CombinedViewTableName);

        table.Columns.Add(new DataColumn("GyartoId", typeof(int)) { AllowDBNull = false });
        table.Columns.Add(new DataColumn("GyartoNev", typeof(string)) { AllowDBNull = false });
        table.Columns.Add(new DataColumn("Orszag", typeof(string)) { AllowDBNull = false });
        table.Columns.Add(new DataColumn("Kapcsolattarto", typeof(string)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("Telefonszam", typeof(string)) { AllowDBNull = false });
        table.Columns.Add(new DataColumn("Email", typeof(string)) { AllowDBNull = true });

        table.Columns.Add(new DataColumn("TermekId", typeof(int)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("Cikkszam", typeof(string)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("TermekNev", typeof(string)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("TermekTipus", typeof(string)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("Szin", typeof(string)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("KiszerelesLiter", typeof(decimal)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("BeszerzesiAr", typeof(decimal)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("NettoAr", typeof(decimal)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("BruttoAr", typeof(decimal)) { AllowDBNull = true });
        table.Columns.Add(new DataColumn("RaktarKeszletDb", typeof(int)) { AllowDBNull = true });

        return table;
    }
}
