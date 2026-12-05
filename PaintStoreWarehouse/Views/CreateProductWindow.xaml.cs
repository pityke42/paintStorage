using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;

namespace PaintStoreWarehouse.Views;

public partial class CreateProductWindow : Window
{
    private readonly WarehouseRepository _repository;

    public bool HasChanges { get; private set; }

    public CreateProductWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            DataTable manufacturers = _repository.GetManufacturers();
            CmbManufacturer.ItemsSource = manufacturers.DefaultView;

            if (manufacturers.Rows.Count == 0)
            {
                DialogHelper.ShowWarning(
                    "Jelenleg nincs egyetlen gyártó sem az adatbázisban.\nElőbb vegyen fel legalább egy gyártót, mielőtt új terméket rögzít!",
                    "Hiányzó gyártó");
                BtnSave.IsEnabled = false;
            }
            else
            {
                CmbManufacturer.SelectedIndex = 0;
            }

            CmbProductType.ItemsSource = _repository.GetProductTypes();
            TxtSku.Focus();
        }
        catch (Exception ex)
        {
            BtnSave.IsEnabled = false;
            DialogHelper.ShowError(
                $"Nem sikerült betölteni a gyártó- vagy terméktípus-listát:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnCalculateGrossPrice_Click(object sender, RoutedEventArgs e)
    {
        ProductFormHelper.ApplyGrossPriceFromNetPrice(TxtNetPrice, TxtGrossPrice);
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        (PaintProduct product, List<string> errors) = ProductFormHelper.ParseAndValidateProduct(
            productId: 0,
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

        if (DialogHelper.ShowValidationErrorsIfAny(errors, "Kérem, javítsa az alábbi hibákat a mentés előtt:"))
        {
            return;
        }

        try
        {
            _repository.AddProduct(product);
            HasChanges = true;

            DialogHelper.ShowInfo(
                $"A(z) „{product.ProductName}” ({product.Sku}) festéktermék sikeresen rögzítve lett.",
                "Sikeres mentés");

            DialogResult = true;
            Close();
        }
        catch (InvalidOperationException ex)
        {
            DialogHelper.ShowWarning(ex.Message, "Mentés sikertelen");
        }
        catch (Exception ex)
        {
            DialogHelper.ShowError(
                $"Váratlan hiba történt a termék mentése közben:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
