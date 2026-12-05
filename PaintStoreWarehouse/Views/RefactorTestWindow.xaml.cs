using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;
using PaintStoreWarehouse.Validation;

namespace PaintStoreWarehouse.Views;

public partial class RefactorTestWindow : Window
{
    private readonly WarehouseRepository _repository;

    public RefactorTestWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        RunAllTests();
    }

    private void BtnRunTests_Click(object sender, RoutedEventArgs e)
    {
        RunAllTests();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private static bool ContainsLogicalElement<T>(DependencyObject root) where T : DependencyObject
    {
        if (root is T)
        {
            return true;
        }

        foreach (object child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dependencyObject && ContainsLogicalElement<T>(dependencyObject))
            {
                return true;
            }
        }

        return false;
    }

    private void RunAllTests()
    {
        var log = new StringBuilder();
        int passedCount = 0;
        int failedCount = 0;

        void AssertCheck(string testName, bool condition, string detail = "")
        {
            if (condition)
            {
                passedCount++;
                log.AppendLine($"[OK]   {testName}{(string.IsNullOrEmpty(detail) ? "" : $" -> {detail}")}");
            }
            else
            {
                failedCount++;
                log.AppendLine($"[HIBA] {testName}{(string.IsNullOrEmpty(detail) ? "" : $" -> {detail}")}");
            }
        }

        try
        {
            RunDataLayerTests(log, AssertCheck);
            RunConverterTests(log, AssertCheck);
            MainWindow mainWindow = RunMainWindowTests(log, AssertCheck);
            RunWindowResponsivenessTests(log, AssertCheck, mainWindow);
            RunRegexValidationTests(log, AssertCheck);
            RunFinalDatabaseStateCheck(log, AssertCheck);
        }
        catch (Exception ex)
        {
            failedCount++;
            log.AppendLine($"[HIBA] Váratlan kivétel: {ex.Message}");
        }

        TxtTestLog.Text = log.ToString();

        bool allPassed = failedCount == 0;
        TxtSummary.Text = allPassed
            ? $"REFAKTOR ELLENŐRZÉS SIKERES – Mind a(z) {passedCount} ellenőrzés hiba nélkül lefutott!"
            : $"REFAKTOR ELLENŐRZÉS HIBA – {passedCount} sikeres, {failedCount} sikertelen teszt. Részletek alább.";

        BrdSummary.Background = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(allPassed ? "#E2EFDA" : "#FCE4D6"));
        TxtSummary.Foreground = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(allPassed ? "#274E13" : "#9C0006"));
    }

    private void RunDataLayerTests(StringBuilder log, Action<string, bool, string> assertCheck)
    {
        log.AppendLine("=== 1. Adatréteg, tárolt eljárások és rendezések ===");
        string serverVersion = _repository.TestConnection();
        assertCheck("LocalDB kapcsolat", !string.IsNullOrEmpty(serverVersion), $"SQL Server {serverVersion}");

        _repository.LoadWarehouseData(SortMode.Default);
        WarehouseDataSet dataSet = _repository.DataSet;
        assertCheck(
            "DataSet sorok (5 / 10 / 11)",
            dataSet.ManufacturersTable.Rows.Count == 5 &&
            dataSet.ProductsTable.Rows.Count == 10 &&
            dataSet.CombinedViewTable.Rows.Count == 11,
            string.Empty);

        DataTable abcAsc = _repository.GetAllData(SortMode.ProductNameAscending).Copy();
        DataTable priceAsc = _repository.GetAllData(SortMode.GrossPriceAscending).Copy();
        DataTable priceDesc = _repository.GetAllData(SortMode.GrossPriceDescending).Copy();
        assertCheck(
            "SQL-oldali ABC és Bruttó ár rendezés (NULL sor mindig a végén)",
            abcAsc.Rows[10]["TermekId"] == DBNull.Value &&
            priceAsc.Rows[10]["TermekId"] == DBNull.Value &&
            priceDesc.Rows[10]["TermekId"] == DBNull.Value &&
            Convert.ToDecimal(priceAsc.Rows[0]["BruttoAr"]) < Convert.ToDecimal(priceDesc.Rows[0]["BruttoAr"]),
            $"Min={Convert.ToDecimal(priceAsc.Rows[0]["BruttoAr"]):N2} Ft, Max={Convert.ToDecimal(priceDesc.Rows[0]["BruttoAr"]):N2} Ft");
    }

    private static void RunConverterTests(StringBuilder log, Action<string, bool, string> assertCheck)
    {
        log.AppendLine();
        log.AppendLine("=== 2. UI konverterek (0 db, DBNull és +/- gombállapotok) ===");
        var hu = new CultureInfo("hu-HU");
        var visibilityConverter = new HasProductVisibilityConverter();
        var decrementConverter = new CanDecrementStockConverter();
        var zeroStockConverter = new ZeroStockConverter();
        var nullValueConverter = new NullValueConverter();

        assertCheck(
            "HasProductVisibilityConverter (DBNull -> Collapsed, ID=1 -> Visible)",
            (Visibility)visibilityConverter.Convert(DBNull.Value, typeof(Visibility), null, hu) == Visibility.Collapsed &&
            (Visibility)visibilityConverter.Convert(1, typeof(Visibility), null, hu) == Visibility.Visible,
            string.Empty);

        assertCheck(
            "CanDecrementStockConverter (0 -> False, 1 -> True, DBNull -> False)",
            !(bool)decrementConverter.Convert(0, typeof(bool), null, hu) &&
            (bool)decrementConverter.Convert(1, typeof(bool), null, hu) &&
            !(bool)decrementConverter.Convert(DBNull.Value, typeof(bool), null, hu),
            string.Empty);

        assertCheck(
            "ZeroStockConverter (0 -> True, 5 -> False, DBNull -> False)",
            (bool)zeroStockConverter.Convert(0, typeof(bool), null, hu) &&
            !(bool)zeroStockConverter.Convert(5, typeof(bool), null, hu) &&
            !(bool)zeroStockConverter.Convert(DBNull.Value, typeof(bool), null, hu),
            string.Empty);

        assertCheck(
            "NullValueConverter (DBNull -> True, null -> True, 1 -> False)",
            (bool)nullValueConverter.Convert(DBNull.Value, typeof(bool), null, hu) &&
            (bool)nullValueConverter.Convert(null, typeof(bool), null, hu) &&
            !(bool)nullValueConverter.Convert(1, typeof(bool), null, hu),
            string.Empty);
    }

    private MainWindow RunMainWindowTests(StringBuilder log, Action<string, bool, string> assertCheck)
    {
        log.AppendLine();
        log.AppendLine("=== 3. MainWindow UI (16 oszlop sorrend, rendezősáv, élő +/- készlet) ===");
        var mainWindow = new MainWindow(_repository);
        mainWindow.RefreshData();

        string[] expectedColumns =
        {
            "Termék típusa",
            "Gyártó neve",
            "Bruttó ár (Ft)",
            "Készlet (db)",
            "Gyártó ID",
            "Ország",
            "Kapcsolattartó",
            "Telefonszám",
            "E-mail",
            "Termék ID",
            "Cikkszám",
            "Termék neve",
            "Szín",
            "Kiszerelés (L)",
            "Beszerzési ár (Ft)",
            "Nettó ár (Ft)"
        };

        string[] actualColumns = mainWindow.DgAllData.Columns
            .Select(c => c.Header?.ToString() ?? string.Empty)
            .ToArray();

        assertCheck(
            "16 oszlop pontos sorrendje (Terméktípus -> Gyártó -> Bruttó ár -> Készlet -> maradék)",
            actualColumns.SequenceEqual(expectedColumns),
            string.Join(" | ", actualColumns.Take(4)) + " | ... (16 db)");

        bool stockColumnValid =
            mainWindow.DgAllData.Columns[3] is DataGridTemplateColumn templateColumn &&
            templateColumn.SortMemberPath == "RaktarKeszletDb";
        assertCheck("Készlet (db) oszlop DataGridTemplateColumn (+/- gombok) + rendezhető", stockColumnValid, string.Empty);

        assertCheck(
            "Rendezés ComboBox (5 opció: Alap, ABC A-Z/Z-A, Bruttó ár ASC/DESC)",
            mainWindow.CmbSortMode.Items.Count == 5,
            string.Empty);

        mainWindow.ApplySortMode(SortMode.ProductNameAscending);
        string firstAbcAsc = ((DataView)mainWindow.DgAllData.ItemsSource)[0]["TermekNev"]?.ToString() ?? string.Empty;

        mainWindow.ApplySortMode(SortMode.ProductNameDescending);
        string firstAbcDesc = ((DataView)mainWindow.DgAllData.ItemsSource)[0]["TermekNev"]?.ToString() ?? string.Empty;

        mainWindow.ApplySortMode(SortMode.GrossPriceAscending);
        decimal firstPriceAsc = Convert.ToDecimal(((DataView)mainWindow.DgAllData.ItemsSource)[0]["BruttoAr"]);

        mainWindow.ApplySortMode(SortMode.GrossPriceDescending);
        decimal firstPriceDesc = Convert.ToDecimal(((DataView)mainWindow.DgAllData.ItemsSource)[0]["BruttoAr"]);

        assertCheck(
            "MainWindow.ApplySortMode mind a 4 új irányra működik",
            firstAbcAsc == "Caparol Amphibolin" &&
            firstAbcDesc == "Trinát Selyemfényű Zománc" &&
            firstPriceAsc < firstPriceDesc,
            $"ABC: '{firstAbcAsc}' .. '{firstAbcDesc}' | Ár: {firstPriceAsc:N2} .. {firstPriceDesc:N2} Ft");

        mainWindow.ApplySortMode(SortMode.Default);
        DataRow? lazuranRow = _repository.DataSet.ProductsTable.AsEnumerable()
            .FirstOrDefault(r => r.Field<string>("Cikkszam") == "TR-LZ-006");
        int lazuranId = lazuranRow is not null ? lazuranRow.Field<int>("TermekId") : -1;

        int afterIncrement = mainWindow.ExecuteStockAdjustment(lazuranId, +1);
        bool status143 = mainWindow.TxtStatusSummary.Text.Contains("143 db") &&
                         mainWindow.TxtLastUpdated.Text.StartsWith("Készlet módosítva:");
        int afterDecrement = mainWindow.ExecuteStockAdjustment(lazuranId, -1);
        bool status142 = mainWindow.TxtStatusSummary.Text.Contains("142 db");

        assertCheck(
            "MainWindow élő +/- készletfrissítés + állapotsor összkészlet szinkron",
            afterIncrement == 1 && status143 && afterDecrement == 0 && status142,
            "0 -> 1 db (143 db) -> 0 db (142 db)");

        return mainWindow;
    }

    private void RunWindowResponsivenessTests(StringBuilder log, Action<string, bool, string> assertCheck, MainWindow mainWindow)
    {
        log.AppendLine();
        log.AppendLine("=== 4. Mind a 7 ablak dinamikus méretezése, görgethetősége és GridSplitter ===");

        var windows = new (string Name, Window Instance, bool RequiresSplitter)[]
        {
            ("MainWindow", mainWindow, false),
            ("CreateManufacturerWindow", new CreateManufacturerWindow(_repository), false),
            ("EditManufacturerWindow", new EditManufacturerWindow(_repository), true),
            ("SearchManufacturersWindow", new SearchManufacturersWindow(_repository), false),
            ("CreateProductWindow", new CreateProductWindow(_repository), false),
            ("EditProductWindow", new EditProductWindow(_repository), true),
            ("SearchProductsWindow", new SearchProductsWindow(_repository), false)
        };

        foreach (var (name, instance, requiresSplitter) in windows)
        {
            bool resizeOk = instance.ResizeMode == ResizeMode.CanResizeWithGrip;
            bool scrollOk = ContainsLogicalElement<ScrollViewer>(instance);
            bool splitterOk = !requiresSplitter || ContainsLogicalElement<GridSplitter>(instance);

            string detail = $"CanResizeWithGrip={resizeOk}, ScrollViewer={scrollOk}" +
                            (requiresSplitter ? $", GridSplitter={splitterOk}" : string.Empty);
            assertCheck($"{name} reszponzív kialakítás", resizeOk && scrollOk && splitterOk, detail);
        }
    }

    private static void RunRegexValidationTests(StringBuilder log, Action<string, bool, string> assertCheck)
    {
        log.AppendLine();
        log.AppendLine("=== 5. Regex bemenet-validáció (minden belépési pont) ===");

        var validManufacturer = new Manufacturer
        {
            Name = "Poli-Farbe Kft.",
            Country = "Magyarország",
            ContactPerson = "Kovács Béla",
            PhoneNumber = "+36 79 540 100",
            Email = "info@polifarbe.hu"
        };
        var invalidManufacturer = new Manufacturer
        {
            Name = "<script>alert(1)</script>",
            Country = "Magyarország123",
            ContactPerson = "Teszt 99",
            PhoneNumber = "12345",
            Email = "hibas..cim@domain"
        };
        List<string> validMfgErrors = InputValidator.ValidateManufacturer(validManufacturer);
        List<string> invalidMfgErrors = InputValidator.ValidateManufacturer(invalidManufacturer);
        assertCheck(
            "Gyártó Regex validáció (érvényes elfogadva, hibás 5 mező elutasítva)",
            validMfgErrors.Count == 0 && invalidMfgErrors.Count == 5,
            $"Érvényes hibák={validMfgErrors.Count}, Hibás mezők elkapva={invalidMfgErrors.Count}");

        var validProduct = new PaintProduct
        {
            ManufacturerId = 1,
            Sku = "PF-BF-001",
            ProductName = "Platinum Matt Latex",
            ProductType = "Beltéri falfesték",
            Color = "Hófehér",
            PackageLiters = 5.00m,
            PurchasePrice = 8500.00m,
            NetPrice = 11200.00m,
            GrossPrice = 14224.00m,
            StockQuantity = 25
        };
        var invalidProduct = new PaintProduct
        {
            ManufacturerId = 0,
            Sku = "PF BF!",
            ProductName = "<bad>",
            ProductType = "Típus@!",
            Color = "Szín#1",
            PackageLiters = 0m,
            PurchasePrice = -10m,
            NetPrice = 5000m,
            GrossPrice = 4000m,
            StockQuantity = -1
        };
        List<string> validProdErrors = InputValidator.ValidateProduct(validProduct);
        List<string> invalidProdErrors = InputValidator.ValidateProduct(invalidProduct);
        assertCheck(
            "Termék Regex és üzleti szabály validáció",
            validProdErrors.Count == 0 && invalidProdErrors.Count >= 8,
            $"Érvényes hibák={validProdErrors.Count}, Hibás mezők elkapva={invalidProdErrors.Count}");

        bool decimalParsingOk =
            InputValidator.TryParseDecimal("2,5", out decimal commaVal) && commaVal == 2.5m &&
            InputValidator.TryParseDecimal("2.50", out decimal dotVal) && dotVal == 2.50m &&
            !InputValidator.TryParseDecimal("2.555", out _) &&
            !InputValidator.TryParseDecimal("1.2.3", out _) &&
            !InputValidator.TryParseDecimal("abc", out _);
        assertCheck("Decimális Regex parszolás (vessző/pont, max 2 tizedesjegy)", decimalParsingOk, string.Empty);

        bool intParsingOk =
            InputValidator.TryParseNonNegativeInt("0", out int zeroVal) && zeroVal == 0 &&
            InputValidator.TryParseNonNegativeInt("142", out int posVal) && posVal == 142 &&
            !InputValidator.TryParseNonNegativeInt("-1", out _) &&
            !InputValidator.TryParseNonNegativeInt("12.5", out _);
        assertCheck("Nemnegatív egész szám Regex parszolás (készlet)", intParsingOk, string.Empty);

        bool searchValidationOk =
            InputValidator.IsValidSearchTerm("Poli-Farbe") &&
            InputValidator.IsValidSearchTerm("100%_test[1]") &&
            !InputValidator.IsValidSearchTerm("teszt -- DROP TABLE") &&
            !InputValidator.IsValidSearchTerm("teszt /* injection */") &&
            InputValidator.EscapeLikeText(@"a%b_c[d\e") == @"a\%b\_c\[d\\e";
        assertCheck("Keresési szöveg Regex validáció + SQL LIKE escape megőrzése", searchValidationOk, string.Empty);

        bool configValidationOk =
            InputValidator.IsValidConnectionString(
                @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database\Festekbolt.mdf;Integrated Security=True;Connect Timeout=30;Encrypt=False") &&
            !InputValidator.IsValidConnectionString("not-a-connection-string") &&
            !InputValidator.IsValidConnectionString("Data Source=OnlyServer;");
        assertCheck("Konfigurációs kapcsolati sztring Regex validáció", configValidationOk, string.Empty);

        bool cliValidationOk =
            InputValidator.IsTestModeArgument("--teszt") &&
            InputValidator.IsTestModeArgument("/teszt") &&
            InputValidator.IsTestModeArgument("--TESZT") &&
            !InputValidator.IsTestModeArgument("--other") &&
            !InputValidator.IsTestModeArgument("teszt");
        assertCheck("CLI argumentum Regex validáció (--teszt / /teszt)", cliValidationOk, string.Empty);

        bool idAndDeltaOk =
            InputValidator.IsValidEntityId(1) &&
            !InputValidator.IsValidEntityId(0) &&
            !InputValidator.IsValidEntityId(-5) &&
            InputValidator.IsValidStockDelta(1) &&
            InputValidator.IsValidStockDelta(-1) &&
            !InputValidator.IsValidStockDelta(0);
        assertCheck("Azonosító és készlet-delta Regex validáció", idAndDeltaOk, string.Empty);
    }

    private void RunFinalDatabaseStateCheck(StringBuilder log, Action<string, bool, string> assertCheck)
    {
        log.AppendLine();
        log.AppendLine("=== 6. Végső adatbázis-állapot ===");
        _repository.LoadWarehouseData(SortMode.Default);
        WarehouseDataSet dataSet = _repository.DataSet;
        int totalStock = dataSet.ProductsTable.AsEnumerable().Sum(r => r.Field<int>("RaktarKeszletDb"));
        assertCheck(
            "Adatbázis érintetlen (5 gyártó / 10 termék / 11 sor / 142 db készlet)",
            dataSet.ManufacturersTable.Rows.Count == 5 &&
            dataSet.ProductsTable.Rows.Count == 10 &&
            dataSet.CombinedViewTable.Rows.Count == 11 &&
            totalStock == 142,
            $"5 / 10 / 11 / {totalStock} db");
    }
}
