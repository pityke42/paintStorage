using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;

namespace PaintStoreWarehouse.Views;

public partial class EditProductWindow : Window
{
    private readonly WarehouseRepository _repository;
    private int? _selectedProductId;

    public bool HasChanges { get; private set; }

    public EditProductWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadLookupLists();
        LoadProductsList();
    }

    private void LoadLookupLists()
    {
        try
        {
            CmbManufacturer.ItemsSource = _repository.GetManufacturers().DefaultView;
            RefreshProductTypeComboBox();
        }
        catch (Exception ex)
        {
            DialogHelper.ShowError(
                $"Nem sikerült betölteni a gyártó- vagy terméktípus-listát:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void RefreshProductTypeComboBox()
    {
        string currentText = CmbProductType.Text;
        CmbProductType.ItemsSource = _repository.GetProductTypes();
        CmbProductType.Text = currentText;
    }

    private void LoadProductsList(int? selectProductId = null)
    {
        try
        {
            DataTable products = _repository.GetProductsWithManufacturer();
            DgProducts.ItemsSource = products.DefaultView;

            if (products.Rows.Count == 0)
            {
                ClearEditorFields();
                return;
            }

            if (selectProductId.HasValue && TrySelectRowById(selectProductId.Value))
            {
                return;
            }

            DgProducts.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            ClearEditorFields();
            DialogHelper.ShowError(
                $"Nem sikerült betölteni a festéktermékek listáját:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private bool TrySelectRowById(int productId)
    {
        foreach (object item in DgProducts.Items)
        {
            if (item is DataRowView rowView &&
                Convert.ToInt32(rowView["TermekId"]) == productId)
            {
                DgProducts.SelectedItem = item;
                DgProducts.ScrollIntoView(item);
                return true;
            }
        }

        return false;
    }

    private void DgProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgProducts.SelectedItem is not DataRowView rowView)
        {
            ClearEditorFields();
            return;
        }

        int productId = Convert.ToInt32(rowView["TermekId"]);
        _selectedProductId = productId;

        TxtProductId.Text = productId.ToString();
        CmbManufacturer.SelectedValue = Convert.ToInt32(rowView["GyartoId"]);
        TxtSku.Text = rowView["Cikkszam"]?.ToString() ?? string.Empty;
        TxtProductName.Text = rowView["TermekNev"]?.ToString() ?? string.Empty;

        CmbProductType.SelectedIndex = -1;
        CmbProductType.Text = rowView["TermekTipus"]?.ToString() ?? string.Empty;

        TxtColor.Text = rowView["Szin"]?.ToString() ?? string.Empty;
        TxtPackageLiters.Text = Convert.ToDecimal(rowView["KiszerelesLiter"]).ToString("0.00", CultureInfo.CurrentCulture);
        TxtPurchasePrice.Text = Convert.ToDecimal(rowView["BeszerzesiAr"]).ToString("0.00", CultureInfo.CurrentCulture);
        TxtNetPrice.Text = Convert.ToDecimal(rowView["NettoAr"]).ToString("0.00", CultureInfo.CurrentCulture);
        TxtGrossPrice.Text = Convert.ToDecimal(rowView["BruttoAr"]).ToString("0.00", CultureInfo.CurrentCulture);
        TxtStockQuantity.Text = Convert.ToInt32(rowView["RaktarKeszletDb"]).ToString(CultureInfo.CurrentCulture);
    }

    private void ClearEditorFields()
    {
        _selectedProductId = null;
        TxtProductId.Text = string.Empty;
        CmbManufacturer.SelectedIndex = -1;
        TxtSku.Text = string.Empty;
        TxtProductName.Text = string.Empty;
        CmbProductType.SelectedIndex = -1;
        CmbProductType.Text = string.Empty;
        TxtColor.Text = string.Empty;
        TxtPackageLiters.Text = string.Empty;
        TxtPurchasePrice.Text = string.Empty;
        TxtNetPrice.Text = string.Empty;
        TxtGrossPrice.Text = string.Empty;
        TxtStockQuantity.Text = string.Empty;
    }

    private void BtnCalculateGrossPrice_Click(object sender, RoutedEventArgs e)
    {
        ProductFormHelper.ApplyGrossPriceFromNetPrice(TxtNetPrice, TxtGrossPrice);
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedProductId.HasValue)
        {
            DialogHelper.ShowInfo(
                "Kérem, előbb válasszon ki egy terméket a felső listából!",
                "Nincs kiválasztott termék");
            return;
        }

        (PaintProduct updated, List<string> errors) = ProductFormHelper.ParseAndValidateProduct(
            productId: _selectedProductId.Value,
            selectedManufacturerValue: CmbManufacturer.SelectedValue,
            sku: TxtSku.Text,
            productName: TxtProductName.Text,
            productType: CmbProductType.Text,
            color: TxtColor.Text,
            packageLitersText: TxtPackageLiters.Text,
            purchasePriceText: TxtPurchasePrice.Text,
            netPriceText: TxtNetPrice.Text,
            grossPriceText: TxtGrossPrice.Text,
            stockQuantityText: TxtStockQuantity.Text);

        if (DialogHelper.ShowValidationErrorsIfAny(errors, "Kérem, javítsa az alábbi hibákat a módosítás mentése előtt:"))
        {
            return;
        }

        try
        {
            _repository.UpdateProduct(updated);
            HasChanges = true;

            DialogHelper.ShowInfo(
                $"A(z) „{updated.ProductName}” ({updated.Sku}) termék adatai sikeresen módosítva lettek.",
                "Sikeres módosítás");

            RefreshProductTypeComboBox();
            LoadProductsList(updated.ProductId);
        }
        catch (InvalidOperationException ex)
        {
            DialogHelper.ShowWarning(ex.Message, "Módosítás sikertelen");
        }
        catch (Exception ex)
        {
            DialogHelper.ShowError(
                $"Váratlan hiba történt a termék módosítása közben:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedProductId.HasValue)
        {
            DialogHelper.ShowInfo(
                "Kérem, előbb válasszon ki egy terméket a felső listából!",
                "Nincs kiválasztott termék");
            return;
        }

        int productId = _selectedProductId.Value;
        string displayName = string.IsNullOrWhiteSpace(TxtProductName.Text)
            ? $"ID: {productId}"
            : $"{TxtProductName.Text.Trim()} ({TxtSku.Text.Trim()})";

        bool confirmed = DialogHelper.ConfirmAction(
            $"Biztosan törölni kívánja a(z) „{displayName}” festékterméket az adatbázisból?",
            "Termék törlésének megerősítése");

        if (!confirmed)
        {
            return;
        }

        try
        {
            _repository.DeleteProduct(productId);
            HasChanges = true;

            DialogHelper.ShowInfo(
                $"A(z) „{displayName}” termék sikeresen törölve lett.",
                "Sikeres törlés");

            RefreshProductTypeComboBox();
            LoadProductsList();
        }
        catch (InvalidOperationException ex)
        {
            DialogHelper.ShowWarning(ex.Message, "Törlés sikertelen");
        }
        catch (Exception ex)
        {
            DialogHelper.ShowError(
                $"Váratlan hiba történt a termék törlése közben:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
