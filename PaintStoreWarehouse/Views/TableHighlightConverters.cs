using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using PaintStoreWarehouse.Models;
using PaintStoreWarehouse.Validation;

namespace PaintStoreWarehouse.Views;

public class ZeroStockConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || value == DBNull.Value)
        {
            return false;
        }

        if (value is int intValue)
        {
            return intValue == 0;
        }

        return int.TryParse(value.ToString(), out int parsed) && parsed == 0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class NullValueConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is null || value == DBNull.Value;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class HasProductVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (value is null || value == DBNull.Value)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class CanDecrementStockConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || value == DBNull.Value)
        {
            return false;
        }

        if (value is int intValue)
        {
            return intValue > 0;
        }

        return int.TryParse(value.ToString(), out int parsed) && parsed > 0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

internal static class DialogHelper
{
    public static void ShowInfo(string message, string title)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public static void ShowWarning(string message, string title)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public static void ShowError(string message, string title)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public static bool ConfirmAction(string message, string title)
    {
        return MessageBox.Show(
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public static bool ShowValidationErrorsIfAny(List<string> errors, string headerMessage)
    {
        if (errors.Count == 0)
        {
            return false;
        }

        ShowWarning(
            headerMessage + "\n\n• " + string.Join("\n• ", errors),
            "Hibás vagy hiányos adatok");
        return true;
    }

    public static void ApplySearchResultBannerStyle(FrameworkElement host, Border banner, TextBlock summaryText, int matchCount)
    {
        if (matchCount == 0)
        {
            banner.Background = (Brush)host.FindResource("WarnBgBrush");
            summaryText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5C4400"));
        }
        else
        {
            banner.Background = (Brush)host.FindResource("LightBlueBrush");
            summaryText.Foreground = (Brush)host.FindResource("DarkNavyBrush");
        }
    }
}

internal static class ProductFormHelper
{
    public static void ApplyGrossPriceFromNetPrice(TextBox netPriceBox, TextBox grossPriceBox)
    {
        if (!InputValidator.TryParseDecimal(netPriceBox.Text, out decimal netPrice) || netPrice <= 0m)
        {
            DialogHelper.ShowWarning(
                "A bruttó ár kiszámításához előbb adjon meg egy 0-nál nagyobb, érvényes nettó árat (pl. 7990 vagy 7990,50)!",
                "Érvénytelen nettó ár");
            netPriceBox.Focus();
            return;
        }

        decimal grossPrice = InputValidator.CalculateGrossPrice(netPrice);
        grossPriceBox.Text = grossPrice.ToString("0.00", CultureInfo.CurrentCulture);
    }

    public static (PaintProduct Product, List<string> Errors) ParseAndValidateProduct(
        int productId,
        object? selectedManufacturerValue,
        string sku,
        string productName,
        string productType,
        string color,
        string packageLitersText,
        string purchasePriceText,
        string netPriceText,
        string grossPriceText,
        string stockQuantityText)
    {
        var errors = new List<string>();

        int manufacturerId = 0;
        if (selectedManufacturerValue is not null && selectedManufacturerValue != DBNull.Value)
        {
            manufacturerId = Convert.ToInt32(selectedManufacturerValue);
        }

        bool packageOk = InputValidator.TryParseDecimal(packageLitersText, out decimal packageLiters);
        if (!packageOk)
        {
            errors.Add("A kiszerelés (L) mezőbe érvényes számot adjon meg (pl. 2,5 vagy 2.5).");
        }

        bool purchaseOk = InputValidator.TryParseDecimal(purchasePriceText, out decimal purchasePrice);
        if (!purchaseOk)
        {
            errors.Add("A beszerzési ár (Ft) mezőbe érvényes számot adjon meg.");
        }

        bool netOk = InputValidator.TryParseDecimal(netPriceText, out decimal netPrice);
        if (!netOk)
        {
            errors.Add("A nettó ár (Ft) mezőbe érvényes számot adjon meg.");
        }

        bool grossOk = InputValidator.TryParseDecimal(grossPriceText, out decimal grossPrice);
        if (!grossOk)
        {
            errors.Add("A bruttó ár (Ft) mezőbe érvényes számot adjon meg (vagy használja a +27% ÁFA számítás gombot).");
        }

        bool stockOk = InputValidator.TryParseNonNegativeInt(stockQuantityText, out int stockQuantity);
        if (!stockOk)
        {
            errors.Add("A raktárkészlet (db) mezőbe érvényes nemnegatív egész számot adjon meg (pl. 0 vagy 12).");
        }

        var product = new PaintProduct
        {
            ProductId = productId,
            ManufacturerId = manufacturerId,
            Sku = sku,
            ProductName = productName,
            ProductType = productType,
            Color = color,
            PackageLiters = packageOk ? packageLiters : 1m,
            PurchasePrice = purchaseOk ? purchasePrice : 1m,
            NetPrice = (netOk && grossOk) ? netPrice : (netOk ? netPrice : 1m),
            GrossPrice = (netOk && grossOk) ? grossPrice : (grossOk ? grossPrice : (netOk && netPrice > 0m ? netPrice : 1m)),
            StockQuantity = stockOk ? stockQuantity : 0
        };

        errors.AddRange(InputValidator.ValidateProduct(product));
        return (product, errors);
    }
}
