using System;
using System.Collections.Generic;
using System.Windows;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Models;
using PaintStoreWarehouse.Validation;

namespace PaintStoreWarehouse.Views;

public partial class CreateManufacturerWindow : Window
{
    private readonly WarehouseRepository _repository;

    public bool HasChanges { get; private set; }

    public CreateManufacturerWindow(WarehouseRepository repository)
    {
        InitializeComponent();
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        TxtName.Focus();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var manufacturer = new Manufacturer
        {
            Name = TxtName.Text,
            Country = TxtCountry.Text,
            ContactPerson = TxtContactPerson.Text,
            PhoneNumber = TxtPhoneNumber.Text,
            Email = TxtEmail.Text
        };

        List<string> errors = InputValidator.ValidateManufacturer(manufacturer);
        if (DialogHelper.ShowValidationErrorsIfAny(errors, "Kérem, javítsa az alábbi hibákat a mentés előtt:"))
        {
            return;
        }

        try
        {
            _repository.AddManufacturer(manufacturer);
            HasChanges = true;

            DialogHelper.ShowInfo(
                $"A(z) „{manufacturer.Name}” gyártó sikeresen rögzítve lett.",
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
                $"Váratlan hiba történt a gyártó mentése közben:\n\n{ex.Message}",
                "Adatbázis-hiba");
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
