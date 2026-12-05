using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;
using PaintStoreWarehouse.Validation;

namespace PaintStoreWarehouse.Views;

public partial class SearchProductsWindow : Window
{
    private readonly WarehouseRepository _repository;

    public SearchProductsWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            CmbProductType.ItemsSource = _repository.GetProductTypes();
            CmbProductType.SelectedIndex = -1;
            CmbProductType.Text = string.Empty;
        }
        catch
        {
        }

        ExecuteSearch();
        TxtProductName.Focus();
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e)
    {
        ExecuteSearch();
    }

    private void BtnClearFilters_Click(object sender, RoutedEventArgs e)
    {
        TxtProductName.Text = string.Empty;
        CmbProductType.SelectedIndex = -1;
        CmbProductType.Text = string.Empty;
        TxtColor.Text = string.Empty;

        ExecuteSearch();
        TxtProductName.Focus();
    }

    private void ExecuteSearch()
    {
        var filter = new ProductSearchFilter
        {
            ProductName = TxtProductName.Text,
            ProductType = CmbProductType.Text,
            Color = TxtColor.Text
        };

        List<string> errors = InputValidator.ValidateProductSearchFilter(filter);
        if (DialogHelper.ShowValidationErrorsIfAny(errors, "Kérem, javítsa az alábbi keresési feltételeket:"))
        {
            return;
        }

        try
        {
            DataTable results = _repository.SearchProducts(filter);
            DgResults.ItemsSource = results.DefaultView;

            int matchCount = results.Rows.Count;
            string filterSummary = FormatActiveFilter(filter);

            TxtResultSummary.Text = matchCount == 0
                ? $"{filterSummary}  |  Nincs a keresési feltételeknek megfelelő festéktermék (0 találat)."
                : $"{filterSummary}  |  Találatok száma: {matchCount} db";

            DialogHelper.ApplySearchResultBannerStyle(this, BrdResultBanner, TxtResultSummary, matchCount);
        }
        catch (Exception ex)
        {
            DgResults.ItemsSource = null;
            TxtResultSummary.Text = "Hiba történt a keresés végrehajtása során.";
            DialogHelper.ShowError(
                $"Nem sikerült végrehajtani a termékek keresését:\n\n{ex.Message}",
                "Keresési hiba");
        }
    }

    private static string FormatActiveFilter(ProductSearchFilter filter)
    {
        var criteria = new List<string>();

        if (!string.IsNullOrWhiteSpace(filter.ProductName))
        {
            criteria.Add($"Termék neve = „{filter.ProductName.Trim()}”");
        }
        if (!string.IsNullOrWhiteSpace(filter.ProductType))
        {
            criteria.Add($"Típus = „{filter.ProductType.Trim()}”");
        }
        if (!string.IsNullOrWhiteSpace(filter.Color))
        {
            criteria.Add($"Szín = „{filter.Color.Trim()}”");
        }

        return criteria.Count == 0
            ? "Aktív szűrő: Nincs (összes festéktermék megjelenítve)"
            : "Aktív szűrő: " + string.Join(" ÉS ", criteria);
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
