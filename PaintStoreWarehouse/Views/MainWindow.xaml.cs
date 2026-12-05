using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;

namespace PaintStoreWarehouse.Views;

public partial class MainWindow : Window
{
    private readonly WarehouseRepository _repository;
    private SortMode _currentSortMode = SortMode.Default;

    public MainWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        RefreshData();
    }

    public void RefreshData()
    {
        try
        {
            foreach (DataGridColumn column in DgAllData.Columns)
            {
                column.SortDirection = null;
            }

            DataTable allData = _repository.GetAllData(_currentSortMode);
            DgAllData.ItemsSource = allData.DefaultView;

            UpdateStatusBar("Utolsó frissítés");
        }
        catch (Exception ex)
        {
            DgAllData.ItemsSource = null;
            TxtStatusSummary.Text = "Hiba történt az adatbázis elérése közben (ellenőrizze az appsetting.json fájlt és a LocalDB kapcsolatot).";
            TxtLastUpdated.Text = $"Sikertelen frissítés: {DateTime.Now:HH:mm:ss}";

            DialogHelper.ShowError(
                $"Nem sikerült betölteni az adatokat az adatbázisból.\n\nOk:\n{ex.Message}",
                "Adatbázis- vagy konfigurációs hiba");
        }
    }

    internal void ApplySortMode(SortMode sortMode)
    {
        _currentSortMode = sortMode;
        RefreshData();
    }

    internal int ExecuteStockAdjustment(int productId, int delta)
    {
        int updatedStock = _repository.AdjustProductStock(productId, delta);
        UpdateStatusBar("Készlet módosítva");
        return updatedStock;
    }

    private void UpdateStatusBar(string actionLabel)
    {
        int displayedRows = _repository.DataSet.CombinedViewTable.Rows.Count;
        int manufacturerCount = _repository.DataSet.ManufacturersTable.Rows.Count;
        int productCount = _repository.DataSet.ProductsTable.Rows.Count;

        int totalStock = 0;
        foreach (DataRow row in _repository.DataSet.ProductsTable.Rows)
        {
            if (row["RaktarKeszletDb"] != DBNull.Value)
            {
                totalStock += Convert.ToInt32(row["RaktarKeszletDb"]);
            }
        }

        TxtStatusSummary.Text =
            $"Összes megjelenített sor: {displayedRows}  |  Gyártók: {manufacturerCount} db  |  Termékek: {productCount} db  |  Összes raktárkészlet: {totalStock:N0} db";
        TxtLastUpdated.Text = $"{actionLabel}: {DateTime.Now:HH:mm:ss}";
    }

    private void CmbSortMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        if (CmbSortMode.SelectedItem is ComboBoxItem item &&
            item.Tag is string tag &&
            Enum.TryParse(tag, out SortMode sortMode))
        {
            ApplySortMode(sortMode);
        }
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        RefreshData();
    }

    private void BtnDecrementStock_Click(object sender, RoutedEventArgs e)
    {
        HandleStockButtonClick(sender, -1);
    }

    private void BtnIncrementStock_Click(object sender, RoutedEventArgs e)
    {
        HandleStockButtonClick(sender, +1);
    }

    private void HandleStockButtonClick(object sender, int delta)
    {
        if (sender is not FrameworkElement element || element.DataContext is not DataRowView rowView)
        {
            return;
        }

        if (rowView["TermekId"] == DBNull.Value)
        {
            return;
        }

        int productId = Convert.ToInt32(rowView["TermekId"]);

        try
        {
            ExecuteStockAdjustment(productId, delta);
        }
        catch (InvalidOperationException ex)
        {
            DialogHelper.ShowWarning(ex.Message, "Készletmódosítás sikertelen");
            RefreshData();
        }
        catch (Exception ex)
        {
            DialogHelper.ShowError(
                $"Váratlan hiba történt a raktárkészlet frissítése közben:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnCreateManufacturer_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateManufacturerWindow(_repository) { Owner = this };
        dialog.ShowDialog();
        if (dialog.HasChanges)
        {
            RefreshData();
        }
    }

    private void BtnEditManufacturer_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new EditManufacturerWindow(_repository) { Owner = this };
        dialog.ShowDialog();
        if (dialog.HasChanges)
        {
            RefreshData();
        }
    }

    private void BtnSearchManufacturers_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SearchManufacturersWindow(_repository) { Owner = this };
        dialog.ShowDialog();
    }

    private void BtnCreateProduct_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateProductWindow(_repository) { Owner = this };
        dialog.ShowDialog();
        if (dialog.HasChanges)
        {
            RefreshData();
        }
    }

    private void BtnEditProduct_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new EditProductWindow(_repository) { Owner = this };
        dialog.ShowDialog();
        if (dialog.HasChanges)
        {
            RefreshData();
        }
    }

    private void BtnSearchProducts_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SearchProductsWindow(_repository) { Owner = this };
        dialog.ShowDialog();
    }
}
