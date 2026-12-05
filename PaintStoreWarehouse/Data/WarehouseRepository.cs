using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using PaintStoreWarehouse.Configuration;
using PaintStoreWarehouse.Models;
using PaintStoreWarehouse.Validation;
using Microsoft.Data.SqlClient;

namespace PaintStoreWarehouse.Data;

public class WarehouseRepository
{
    public static readonly string[] DefaultProductTypes =
    {
        "Beltéri falfesték",
        "Zománcfesték",
        "Alapozó",
        "Lazúr",
        "Homlokzatfesték"
    };

    private const string SpGetAllData = "dbo.sp_OsszesAdatLekerdez";
    private const string SpGetManufacturers = "dbo.sp_GyartokLekerdez";
    private const string SpSearchManufacturers = "dbo.sp_GyartoKeres";
    private const string SpInsertManufacturer = "dbo.sp_GyartoHozzaad";
    private const string SpUpdateManufacturer = "dbo.sp_GyartoModosit";
    private const string SpCountManufacturerProducts = "dbo.sp_GyartoKapcsolodoTermekekSzama";
    private const string SpDeleteManufacturer = "dbo.sp_GyartoTorol";

    private const string SpGetProducts = "dbo.sp_TermekekLekerdez";
    private const string SpGetProductsWithManufacturer = "dbo.sp_TermekekGyartovalLekerdez";
    private const string SpGetProductTypes = "dbo.sp_TermekTipusokLekerdez";
    private const string SpSearchProducts = "dbo.sp_TermekKeres";
    private const string SpInsertProduct = "dbo.sp_TermekHozzaad";
    private const string SpUpdateProduct = "dbo.sp_TermekModosit";
    private const string SpDeleteProduct = "dbo.sp_TermekTorol";
    private const string SpAdjustProductStock = "dbo.sp_TermekKeszletModosit";

    private readonly AppConfigurationService _configurationService;

    public WarehouseDataSet DataSet { get; }

    public WarehouseRepository(AppConfigurationService configurationService)
    {
        _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
        DataSet = new WarehouseDataSet();
    }

    public string TestConnection()
    {
        try
        {
            using SqlConnection connection = CreateConnection();
            connection.Open();
            return connection.ServerVersion;
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "adatbázis-kapcsolódás"), ex);
        }
    }

    public void LoadWarehouseData(SortMode sortMode = SortMode.Default)
    {
        try
        {
            using SqlConnection connection = CreateConnection();
            connection.Open();

            DataSet.ClearTablesSafely();

            FillTable(SpGetManufacturers, connection, DataSet.ManufacturersTable);
            FillTable(SpGetProducts, connection, DataSet.ProductsTable);

            using SqlCommand command = CreateStoredProcedureCommand(SpGetAllData, connection);
            command.Parameters.Add("@RendezesiMod", SqlDbType.NVarChar, 30).Value = MapSortModeParameter(sortMode);
            using var adapter = new SqlDataAdapter(command);
            adapter.Fill(DataSet.CombinedViewTable);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "adatok betöltése"), ex);
        }
    }

    public DataTable GetAllData(SortMode sortMode = SortMode.Default)
    {
        LoadWarehouseData(sortMode);
        return DataSet.CombinedViewTable;
    }

    public DataTable GetManufacturers()
    {
        try
        {
            var result = new DataTable(WarehouseDataSet.ManufacturersTableName);
            using SqlConnection connection = CreateConnection();
            FillTable(SpGetManufacturers, connection, result);
            return result;
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "gyártók lekérdezése"), ex);
        }
    }

    public DataTable SearchManufacturers(ManufacturerSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        EnsureValid(InputValidator.ValidateManufacturerSearchFilter(filter));

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpSearchManufacturers, connection);

            AddLikeParameter(command, "@Nev", filter.Name);
            AddLikeParameter(command, "@Orszag", filter.Country);
            AddLikeParameter(command, "@Kapcsolattarto", filter.ContactPerson);
            AddLikeParameter(command, "@Email", filter.Email);

            var result = new DataTable("ManufacturerSearchResults");
            using var adapter = new SqlDataAdapter(command);
            adapter.Fill(result);
            return result;
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "gyártók keresése"), ex);
        }
    }

    public int AddManufacturer(Manufacturer manufacturer)
    {
        ArgumentNullException.ThrowIfNull(manufacturer);
        EnsureValid(InputValidator.ValidateManufacturer(manufacturer));

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpInsertManufacturer, connection);
            AddManufacturerParameters(command, manufacturer);

            connection.Open();
            int createdId = Convert.ToInt32(command.ExecuteScalar());
            manufacturer.ManufacturerId = createdId;
            return createdId;
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException(
                $"Már létezik '{manufacturer.Name}' nevű gyártó az adatbázisban! A gyártó nevének egyedinek kell lennie.",
                ex);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "új gyártó mentése"), ex);
        }
    }

    public void UpdateManufacturer(Manufacturer manufacturer)
    {
        ArgumentNullException.ThrowIfNull(manufacturer);
        EnsureValidEntityId(manufacturer.ManufacturerId, "Érvénytelen gyártó azonosító.");
        EnsureValid(InputValidator.ValidateManufacturer(manufacturer));

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpUpdateManufacturer, connection);
            command.Parameters.Add("@GyartoId", SqlDbType.Int).Value = manufacturer.ManufacturerId;
            AddManufacturerParameters(command, manufacturer);

            connection.Open();
            int affectedRows = command.ExecuteNonQuery();
            if (affectedRows == 0)
            {
                throw new InvalidOperationException("A módosítani kívánt gyártó már nem található az adatbázisban.");
            }
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException(
                $"Már létezik másik '{manufacturer.Name}' nevű gyártó az adatbázisban! A gyártó nevének egyedinek kell lennie.",
                ex);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "gyártó módosítása"), ex);
        }
    }

    public int CountRelatedProducts(int manufacturerId)
    {
        EnsureValidEntityId(manufacturerId, "Érvénytelen gyártó azonosító.");

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpCountManufacturerProducts, connection);
            command.Parameters.Add("@GyartoId", SqlDbType.Int).Value = manufacturerId;

            connection.Open();
            object? result = command.ExecuteScalar();
            return result is null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "kapcsolódó termékek ellenőrzése"), ex);
        }
    }

    public void DeleteManufacturer(int manufacturerId)
    {
        EnsureValidEntityId(manufacturerId, "Érvénytelen gyártó azonosító.");

        int relatedProducts = CountRelatedProducts(manufacturerId);
        if (relatedProducts > 0)
        {
            throw new InvalidOperationException(
                $"A gyártó nem törölhető, mert {relatedProducts} db festéktermék tartozik hozzá. Előbb törölje vagy sorolja át a termékeket másik gyártóhoz!");
        }

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpDeleteManufacturer, connection);
            command.Parameters.Add("@GyartoId", SqlDbType.Int).Value = manufacturerId;

            connection.Open();
            int affectedRows = command.ExecuteNonQuery();
            if (affectedRows == 0)
            {
                throw new InvalidOperationException("A törölni kívánt gyártó már nem található az adatbázisban.");
            }
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new InvalidOperationException(
                "A gyártó nem törölhető, mert kapcsolódó festéktermékek hivatkoznak rá.",
                ex);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "gyártó törlése"), ex);
        }
    }

    public DataTable GetProductsWithManufacturer()
    {
        try
        {
            var result = new DataTable("ProductsWithManufacturer");
            using SqlConnection connection = CreateConnection();
            FillTable(SpGetProductsWithManufacturer, connection, result);
            return result;
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "termékek lekérdezése"), ex);
        }
    }

    public List<string> GetProductTypes()
    {
        var hungarianComparer = StringComparer.Create(new CultureInfo("hu-HU"), ignoreCase: true);
        var productTypes = new HashSet<string>(DefaultProductTypes, hungarianComparer);

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpGetProductTypes, connection);
            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                string productType = reader.GetString(0).Trim();
                if (!string.IsNullOrEmpty(productType))
                {
                    productTypes.Add(productType);
                }
            }
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "terméktípusok lekérdezése"), ex);
        }

        return productTypes.OrderBy(t => t, hungarianComparer).ToList();
    }

    public DataTable SearchProducts(ProductSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        EnsureValid(InputValidator.ValidateProductSearchFilter(filter));

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpSearchProducts, connection);

            AddLikeParameter(command, "@TermekNev", filter.ProductName);
            AddLikeParameter(command, "@TermekTipus", filter.ProductType);
            AddLikeParameter(command, "@Szin", filter.Color);

            var result = new DataTable("ProductSearchResults");
            using var adapter = new SqlDataAdapter(command);
            adapter.Fill(result);
            return result;
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "termékek keresése"), ex);
        }
    }

    public int AddProduct(PaintProduct product)
    {
        ArgumentNullException.ThrowIfNull(product);
        EnsureValid(InputValidator.ValidateProduct(product));

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpInsertProduct, connection);
            AddProductParameters(command, product);

            connection.Open();
            int createdId = Convert.ToInt32(command.ExecuteScalar());
            product.ProductId = createdId;
            return createdId;
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException(
                $"Már létezik '{product.Sku}' cikkszámú termék az adatbázisban! A cikkszámnak egyedinek kell lennie.",
                ex);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new InvalidOperationException(
                "A termék mentése sikertelen: a kiválasztott gyártó nem létezik, vagy valamelyik érték megsérti az adatbázis-szabályokat.",
                ex);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "új termék mentése"), ex);
        }
    }

    public void UpdateProduct(PaintProduct product)
    {
        ArgumentNullException.ThrowIfNull(product);
        EnsureValidEntityId(product.ProductId, "Érvénytelen termék azonosító.");
        EnsureValid(InputValidator.ValidateProduct(product));

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpUpdateProduct, connection);
            command.Parameters.Add("@TermekId", SqlDbType.Int).Value = product.ProductId;
            AddProductParameters(command, product);

            connection.Open();
            int affectedRows = command.ExecuteNonQuery();
            if (affectedRows == 0)
            {
                throw new InvalidOperationException("A módosítani kívánt termék már nem található az adatbázisban.");
            }
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException(
                $"Már létezik másik '{product.Sku}' cikkszámú termék az adatbázisban! A cikkszámnak egyedinek kell lennie.",
                ex);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new InvalidOperationException(
                "A termék módosítása sikertelen: a kiválasztott gyártó nem létezik, vagy valamelyik érték megsérti az adatbázis-szabályokat.",
                ex);
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "termék módosítása"), ex);
        }
    }

    public void DeleteProduct(int productId)
    {
        EnsureValidEntityId(productId, "Érvénytelen termék azonosító.");

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpDeleteProduct, connection);
            command.Parameters.Add("@TermekId", SqlDbType.Int).Value = productId;

            connection.Open();
            int affectedRows = command.ExecuteNonQuery();
            if (affectedRows == 0)
            {
                throw new InvalidOperationException("A törölni kívánt termék már nem található az adatbázisban.");
            }
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "termék törlése"), ex);
        }
    }

    public int AdjustProductStock(int productId, int delta)
    {
        EnsureValidEntityId(productId, "Érvénytelen termék azonosító.");
        if (!InputValidator.IsValidStockDelta(delta))
        {
            throw new ArgumentException("A készletmódosítás mértéke érvénytelen (0 nem engedélyezett).", nameof(delta));
        }

        try
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = CreateStoredProcedureCommand(SpAdjustProductStock, connection);
            command.Parameters.Add("@TermekId", SqlDbType.Int).Value = productId;
            command.Parameters.Add("@Delta", SqlDbType.Int).Value = delta;

            connection.Open();
            object? scalar = command.ExecuteScalar();
            int updatedStock = scalar is null || scalar == DBNull.Value ? -2 : Convert.ToInt32(scalar);

            if (updatedStock == -2)
            {
                throw new InvalidOperationException("A módosítani kívánt termék már nem található az adatbázisban.");
            }

            if (updatedStock == -1)
            {
                throw new InvalidOperationException("A raktárkészlet nem csökkenthető 0 db alá.");
            }

            SynchronizeStockInDataSet(productId, updatedStock);
            return updatedStock;
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(FormatSqlError(ex, "raktárkészlet módosítása"), ex);
        }
    }

    private SqlConnection CreateConnection()
    {
        string connectionString = _configurationService.LoadConnectionString();
        return new SqlConnection(connectionString);
    }

    private static SqlCommand CreateStoredProcedureCommand(string procedureName, SqlConnection connection)
    {
        return new SqlCommand(procedureName, connection)
        {
            CommandType = CommandType.StoredProcedure
        };
    }

    private static void FillTable(string procedureName, SqlConnection connection, DataTable targetTable)
    {
        using SqlCommand command = CreateStoredProcedureCommand(procedureName, connection);
        using var adapter = new SqlDataAdapter(command);
        adapter.Fill(targetTable);
    }

    private void SynchronizeStockInDataSet(int productId, int updatedStock)
    {
        DataRow? productRow = DataSet.ProductsTable.Rows.Find(productId);
        if (productRow is not null)
        {
            productRow["RaktarKeszletDb"] = updatedStock;
            productRow.AcceptChanges();
        }

        foreach (DataRow combinedRow in DataSet.CombinedViewTable.Rows)
        {
            if (combinedRow["TermekId"] != DBNull.Value &&
                Convert.ToInt32(combinedRow["TermekId"]) == productId)
            {
                combinedRow["RaktarKeszletDb"] = updatedStock;
                combinedRow.AcceptChanges();
                break;
            }
        }
    }

    private static string MapSortModeParameter(SortMode sortMode) => sortMode switch
    {
        SortMode.ProductNameAscending => "TermekNevNovekvo",
        SortMode.ProductNameDescending => "TermekNevCsokkeno",
        SortMode.GrossPriceAscending => "BruttoArNovekvo",
        SortMode.GrossPriceDescending => "BruttoArCsokkeno",
        _ => "Alapertelmezett"
    };

    private static void AddLikeParameter(SqlCommand command, string parameterName, string? rawQuery)
    {
        SqlParameter parameter = command.Parameters.Add(parameterName, SqlDbType.NVarChar, 250);
        if (string.IsNullOrWhiteSpace(rawQuery))
        {
            parameter.Value = DBNull.Value;
        }
        else
        {
            string escaped = InputValidator.EscapeLikeText(rawQuery);
            parameter.Value = $"%{escaped}%";
        }
    }

    private static void AddManufacturerParameters(SqlCommand command, Manufacturer manufacturer)
    {
        command.Parameters.Add("@Nev", SqlDbType.NVarChar, 100).Value = manufacturer.Name;
        command.Parameters.Add("@Orszag", SqlDbType.NVarChar, 60).Value = manufacturer.Country;
        command.Parameters.Add("@Kapcsolattarto", SqlDbType.NVarChar, 100).Value =
            (object?)manufacturer.ContactPerson ?? DBNull.Value;
        command.Parameters.Add("@Telefonszam", SqlDbType.NVarChar, 30).Value = manufacturer.PhoneNumber;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value =
            (object?)manufacturer.Email ?? DBNull.Value;
    }

    private static void AddProductParameters(SqlCommand command, PaintProduct product)
    {
        command.Parameters.Add("@GyartoId", SqlDbType.Int).Value = product.ManufacturerId;
        command.Parameters.Add("@Cikkszam", SqlDbType.NVarChar, 30).Value = product.Sku;
        command.Parameters.Add("@TermekNev", SqlDbType.NVarChar, 120).Value = product.ProductName;
        command.Parameters.Add("@TermekTipus", SqlDbType.NVarChar, 50).Value = product.ProductType;
        command.Parameters.Add("@Szin", SqlDbType.NVarChar, 50).Value = product.Color;

        AddDecimalParameter(command, "@KiszerelesLiter", product.PackageLiters, precision: 6, scale: 2);
        AddDecimalParameter(command, "@BeszerzesiAr", product.PurchasePrice, precision: 10, scale: 2);
        AddDecimalParameter(command, "@NettoAr", product.NetPrice, precision: 10, scale: 2);
        AddDecimalParameter(command, "@BruttoAr", product.GrossPrice, precision: 10, scale: 2);

        command.Parameters.Add("@RaktarKeszletDb", SqlDbType.Int).Value = product.StockQuantity;
    }

    private static void AddDecimalParameter(SqlCommand command, string name, decimal value, byte precision, byte scale)
    {
        var parameter = new SqlParameter(name, SqlDbType.Decimal)
        {
            Precision = precision,
            Scale = scale,
            Value = value
        };
        command.Parameters.Add(parameter);
    }

    private static void EnsureValidEntityId(int id, string errorMessage)
    {
        if (!InputValidator.IsValidEntityId(id))
        {
            throw new InvalidOperationException(errorMessage);
        }
    }

    private static void EnsureValid(List<string> errors)
    {
        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(Environment.NewLine, errors));
        }
    }

    private static string FormatSqlError(SqlException ex, string operationName)
    {
        return $"Adatbázis-hiba történt ({operationName}) [SQL kód: {ex.Number}]: {ex.Message}";
    }
}
