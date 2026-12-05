using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;
using PaintStoreWarehouse.Validation;

namespace PaintStoreWarehouse.Views;

public partial class EditManufacturerWindow : Window
{
    private const string DefaultDeletionRuleMessage =
        "Törlési szabály: Csak olyan gyártó törölhető (szerződésbontás), amelyhez 0 db festéktermék tartozik.";

    private readonly WarehouseRepository _repository;
    private int? _selectedManufacturerId;

    public bool HasChanges { get; private set; }

    public EditManufacturerWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadManufacturersList();
    }

    private void LoadManufacturersList(int? selectManufacturerId = null)
    {
        try
        {
            DataTable manufacturers = _repository.GetManufacturers();
            DgManufacturers.ItemsSource = manufacturers.DefaultView;

            if (manufacturers.Rows.Count == 0)
            {
                ClearEditorFields();
                return;
            }

            if (selectManufacturerId.HasValue && TrySelectRowById(selectManufacturerId.Value))
            {
                return;
            }

            DgManufacturers.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            ClearEditorFields();
            DialogHelper.ShowError(
                $"Nem sikerült betölteni a gyártók listáját:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private bool TrySelectRowById(int manufacturerId)
    {
        foreach (object item in DgManufacturers.Items)
        {
            if (item is DataRowView rowView &&
                Convert.ToInt32(rowView["GyartoId"]) == manufacturerId)
            {
                DgManufacturers.SelectedItem = item;
                DgManufacturers.ScrollIntoView(item);
                return true;
            }
        }

        return false;
    }

    private void DgManufacturers_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgManufacturers.SelectedItem is not DataRowView rowView)
        {
            ClearEditorFields();
            return;
        }

        int manufacturerId = Convert.ToInt32(rowView["GyartoId"]);
        _selectedManufacturerId = manufacturerId;

        TxtManufacturerId.Text = manufacturerId.ToString();
        TxtName.Text = rowView["Nev"]?.ToString() ?? string.Empty;
        TxtCountry.Text = rowView["Orszag"]?.ToString() ?? string.Empty;
        TxtContactPerson.Text = rowView["Kapcsolattarto"] == DBNull.Value
            ? string.Empty
            : rowView["Kapcsolattarto"]?.ToString() ?? string.Empty;
        TxtPhoneNumber.Text = rowView["Telefonszam"]?.ToString() ?? string.Empty;
        TxtEmail.Text = rowView["Email"] == DBNull.Value
            ? string.Empty
            : rowView["Email"]?.ToString() ?? string.Empty;

        UpdateRelationInfoBanner(manufacturerId);
    }

    private void UpdateRelationInfoBanner(int manufacturerId)
    {
        try
        {
            int productCount = _repository.CountRelatedProducts(manufacturerId);
            TxtRelationInfo.Text = productCount == 0
                ? "Ehhez a gyártóhoz jelenleg 0 db festéktermék tartozik – szerződésbontás esetén törölhető."
                : $"Ehhez a gyártóhoz jelenleg {productCount} db festéktermék tartozik – törlése nem engedélyezett, amíg vannak hozzárendelt termékek.";
        }
        catch
        {
            TxtRelationInfo.Text = DefaultDeletionRuleMessage;
        }
    }

    private void ClearEditorFields()
    {
        _selectedManufacturerId = null;
        TxtManufacturerId.Text = string.Empty;
        TxtName.Text = string.Empty;
        TxtCountry.Text = string.Empty;
        TxtContactPerson.Text = string.Empty;
        TxtPhoneNumber.Text = string.Empty;
        TxtEmail.Text = string.Empty;
        TxtRelationInfo.Text = DefaultDeletionRuleMessage;
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedManufacturerId.HasValue)
        {
            DialogHelper.ShowInfo(
                "Kérem, előbb válasszon ki egy gyártót a felső listából!",
                "Nincs kiválasztott gyártó");
            return;
        }

        var updated = new Manufacturer
        {
            ManufacturerId = _selectedManufacturerId.Value,
            Name = TxtName.Text,
            Country = TxtCountry.Text,
            ContactPerson = TxtContactPerson.Text,
            PhoneNumber = TxtPhoneNumber.Text,
            Email = TxtEmail.Text
        };

        List<string> errors = InputValidator.ValidateManufacturer(updated);
        if (DialogHelper.ShowValidationErrorsIfAny(errors, "Kérem, javítsa az alábbi hibákat a módosítás mentése előtt:"))
        {
            return;
        }

        try
        {
            _repository.UpdateManufacturer(updated);
            HasChanges = true;

            DialogHelper.ShowInfo(
                $"A(z) „{updated.Name}” gyártó adatai sikeresen módosítva lettek.",
                "Sikeres módosítás");

            LoadManufacturersList(updated.ManufacturerId);
        }
        catch (InvalidOperationException ex)
        {
            DialogHelper.ShowWarning(ex.Message, "Módosítás sikertelen");
        }
        catch (Exception ex)
        {
            DialogHelper.ShowError(
                $"Váratlan hiba történt a gyártó módosítása közben:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedManufacturerId.HasValue)
        {
            DialogHelper.ShowInfo(
                "Kérem, előbb válasszon ki egy gyártót a felső listából!",
                "Nincs kiválasztott gyártó");
            return;
        }

        int manufacturerId = _selectedManufacturerId.Value;
        string displayName = string.IsNullOrWhiteSpace(TxtName.Text)
            ? $"ID: {manufacturerId}"
            : TxtName.Text.Trim();

        bool confirmed = DialogHelper.ConfirmAction(
            $"Biztosan törölni kívánja a(z) „{displayName}” gyártót az adatbázisból?",
            "Gyártó törlésének megerősítése");

        if (!confirmed)
        {
            return;
        }

        try
        {
            _repository.DeleteManufacturer(manufacturerId);
            HasChanges = true;

            DialogHelper.ShowInfo(
                $"A(z) „{displayName}” gyártó sikeresen törölve lett.",
                "Sikeres törlés");

            LoadManufacturersList();
        }
        catch (InvalidOperationException ex)
        {
            DialogHelper.ShowWarning(ex.Message, "Törlés nem engedélyezett");
        }
        catch (Exception ex)
        {
            DialogHelper.ShowError(
                $"Váratlan hiba történt a gyártó törlése közben:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
