using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;
using PaintStoreWarehouse.Validation;

namespace PaintStoreWarehouse.Views;

public partial class SearchManufacturersWindow : Window
{
    private readonly WarehouseRepository _repository;

    public SearchManufacturersWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ExecuteSearch();
        TxtName.Focus();
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e)
    {
        ExecuteSearch();
    }

    private void BtnClearFilters_Click(object sender, RoutedEventArgs e)
    {
        TxtName.Text = string.Empty;
        TxtCountry.Text = string.Empty;
        TxtContactPerson.Text = string.Empty;
        TxtEmail.Text = string.Empty;

        ExecuteSearch();
        TxtName.Focus();
    }

    private void ExecuteSearch()
    {
        var filter = new ManufacturerSearchFilter
        {
            Name = TxtName.Text,
            Country = TxtCountry.Text,
            ContactPerson = TxtContactPerson.Text,
            Email = TxtEmail.Text
        };

        List<string> errors = InputValidator.ValidateManufacturerSearchFilter(filter);
        if (DialogHelper.ShowValidationErrorsIfAny(errors, "Kérem, javítsa az alábbi keresési feltételeket:"))
        {
            return;
        }

        try
        {
            DataTable results = _repository.SearchManufacturers(filter);
            DgResults.ItemsSource = results.DefaultView;

            int matchCount = results.Rows.Count;
            string filterSummary = FormatActiveFilter(filter);

            TxtResultSummary.Text = matchCount == 0
                ? $"{filterSummary}  |  Nincs a keresési feltételeknek megfelelő gyártó (0 találat)."
                : $"{filterSummary}  |  Találatok száma: {matchCount} db";

            DialogHelper.ApplySearchResultBannerStyle(this, BrdResultBanner, TxtResultSummary, matchCount);
        }
        catch (Exception ex)
        {
            DgResults.ItemsSource = null;
            TxtResultSummary.Text = "Hiba történt a keresés végrehajtása során.";
            DialogHelper.ShowError(
                $"Nem sikerült végrehajtani a gyártók keresését:\n\n{ex.Message}",
                "Keresési hiba");
        }
    }

    private static string FormatActiveFilter(ManufacturerSearchFilter filter)
    {
        var criteria = new List<string>();

        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            criteria.Add($"Gyártó neve = „{filter.Name.Trim()}”");
        }
        if (!string.IsNullOrWhiteSpace(filter.Country))
        {
            criteria.Add($"Ország = „{filter.Country.Trim()}”");
        }
        if (!string.IsNullOrWhiteSpace(filter.ContactPerson))
        {
            criteria.Add($"Kapcsolattartó = „{filter.ContactPerson.Trim()}”");
        }
        if (!string.IsNullOrWhiteSpace(filter.Email))
        {
            criteria.Add($"E-mail = „{filter.Email.Trim()}”");
        }

        return criteria.Count == 0
            ? "Aktív szűrő: Nincs (összes gyártó megjelenítve)"
            : "Aktív szűrő: " + string.Join(" ÉS ", criteria);
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
