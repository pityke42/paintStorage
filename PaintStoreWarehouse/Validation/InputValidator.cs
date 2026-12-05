using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using PaintStoreWarehouse.Models;

namespace PaintStoreWarehouse.Validation;

public static partial class InputValidator
{
    public const decimal VatMultiplier = 1.27m;
    public const decimal MaxPackageLiters = 9999.99m;
    public const decimal MaxPriceHuf = 99999999.99m;

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N}\s\.\-&'(),\/]{0,99}$", RegexOptions.CultureInvariant)]
    private static partial Regex ManufacturerNameRegex();

    [GeneratedRegex(@"^[\p{L}][\p{L}\s\.\-']{0,59}$", RegexOptions.CultureInvariant)]
    private static partial Regex CountryRegex();

    [GeneratedRegex(@"^[\p{L}][\p{L}\s\.\-']{0,99}$", RegexOptions.CultureInvariant)]
    private static partial Regex ContactPersonRegex();

    [GeneratedRegex(@"^(?=.{6,30}$)(?=(?:.*\d){6,})\+?[\d\s\-\/\(\)]+$", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneNumberRegex();

    [GeneratedRegex(@"^(?=.{3,120}$)(?!.*\.\.)[A-Za-z0-9._%+\-]+@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,24}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9\-_\/\.]{1,29}$", RegexOptions.CultureInvariant)]
    private static partial Regex SkuRegex();

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N}\s\.\-&'(),\/%+]{0,119}$", RegexOptions.CultureInvariant)]
    private static partial Regex ProductNameRegex();

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N}\s\.\-\/()]{0,49}$", RegexOptions.CultureInvariant)]
    private static partial Regex ProductTypeRegex();

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N}\s\.\-\/()]{0,49}$", RegexOptions.CultureInvariant)]
    private static partial Regex ColorRegex();

    [GeneratedRegex(@"^[+-]?\d{1,10}(?:[.,]\d{1,2})?$", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalNumberRegex();

    [GeneratedRegex(@"^\d{1,9}$", RegexOptions.CultureInvariant)]
    private static partial Regex NonNegativeIntegerRegex();

    [GeneratedRegex(@"^(?!.*(?:--|\/\*|\*\/))[\p{L}\p{N}\s\.\-@_%+\[\]\\()\/&,']{1,120}$", RegexOptions.CultureInvariant)]
    private static partial Regex SearchTermRegex();

    [GeneratedRegex(@"^(?=.*(?:^|;)\s*(?:Data Source|Server)\s*=[^;]+)(?=.*(?:^|;)\s*(?:AttachDbFilename|Initial Catalog|Database)\s*=[^;]+)(?:[^;\r\n=]+=[^;\r\n]+)(?:;[^;\r\n=]+=[^;\r\n]+)*;?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ConnectionStringRegex();

    [GeneratedRegex(@"^(?:--|\/)teszt$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TestModeArgumentRegex();

    [GeneratedRegex(@"^[1-9]\d{0,8}$", RegexOptions.CultureInvariant)]
    private static partial Regex EntityIdRegex();

    [GeneratedRegex(@"^[+-]?[1-9]\d{0,4}$", RegexOptions.CultureInvariant)]
    private static partial Regex StockDeltaRegex();

    public static string NormalizeRequired(string? value)
    {
        return value?.Trim() ?? string.Empty;
    }

    public static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static bool IsTestModeArgument(string? argument)
    {
        return !string.IsNullOrWhiteSpace(argument) && TestModeArgumentRegex().IsMatch(argument.Trim());
    }

    public static bool IsValidConnectionString(string? connectionString)
    {
        return !string.IsNullOrWhiteSpace(connectionString) && ConnectionStringRegex().IsMatch(connectionString.Trim());
    }

    public static bool IsValidEntityId(int id)
    {
        return id > 0 && EntityIdRegex().IsMatch(id.ToString(CultureInfo.InvariantCulture));
    }

    public static bool IsValidStockDelta(int delta)
    {
        return delta != 0 && StockDeltaRegex().IsMatch(delta.ToString(CultureInfo.InvariantCulture));
    }

    public static bool IsValidSearchTerm(string? term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return true;
        }

        return SearchTermRegex().IsMatch(term.Trim());
    }

    public static bool IsValidPhoneNumber(string? phoneNumber)
    {
        return !string.IsNullOrWhiteSpace(phoneNumber) && PhoneNumberRegex().IsMatch(phoneNumber.Trim());
    }

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return true;
        }

        return EmailRegex().IsMatch(email.Trim());
    }

    public static bool IsValidSku(string? sku)
    {
        return !string.IsNullOrWhiteSpace(sku) && SkuRegex().IsMatch(sku.Trim());
    }

    public static bool TryParseDecimal(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string cleaned = StripWhitespace(text);
        if (!DecimalNumberRegex().IsMatch(cleaned))
        {
            return false;
        }

        string normalized = cleaned.Replace(',', '.');
        return decimal.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);
    }

    public static bool TryParseNonNegativeInt(string? text, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string cleaned = StripWhitespace(text);
        if (!NonNegativeIntegerRegex().IsMatch(cleaned))
        {
            return false;
        }

        return int.TryParse(cleaned, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    public static decimal CalculateGrossPrice(decimal netPrice)
    {
        return Math.Round(netPrice * VatMultiplier, 2, MidpointRounding.AwayFromZero);
    }

    public static bool HasAtMostTwoDecimals(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero) == value;
    }

    public static List<string> ValidateManufacturer(Manufacturer manufacturer)
    {
        var errors = new List<string>();

        manufacturer.Name = NormalizeRequired(manufacturer.Name);
        manufacturer.Country = NormalizeRequired(manufacturer.Country);
        manufacturer.ContactPerson = NormalizeOptional(manufacturer.ContactPerson);
        manufacturer.PhoneNumber = NormalizeRequired(manufacturer.PhoneNumber);
        manufacturer.Email = NormalizeOptional(manufacturer.Email);

        ValidateRequiredTextField(
            manufacturer.Name,
            100,
            ManufacturerNameRegex(),
            "A gyártó neve kötelező mező.",
            "A gyártó neve legfeljebb 100 karakter hosszú lehet.",
            "A gyártó neve érvénytelen karaktereket tartalmaz.",
            errors);

        ValidateRequiredTextField(
            manufacturer.Country,
            60,
            CountryRegex(),
            "A származási ország kötelező mező.",
            "A származási ország legfeljebb 60 karakter hosszú lehet.",
            "A származási ország csak betűket és elválasztó jeleket tartalmazhat.",
            errors);

        if (manufacturer.ContactPerson is not null)
        {
            if (manufacturer.ContactPerson.Length > 100)
            {
                errors.Add("A kapcsolattartó neve legfeljebb 100 karakter hosszú lehet.");
            }
            else if (!ContactPersonRegex().IsMatch(manufacturer.ContactPerson))
            {
                errors.Add("A kapcsolattartó neve csak betűket és elválasztó jeleket tartalmazhat.");
            }
        }

        if (string.IsNullOrEmpty(manufacturer.PhoneNumber))
        {
            errors.Add("A telefonszám kötelező mező.");
        }
        else if (manufacturer.PhoneNumber.Length > 30)
        {
            errors.Add("A telefonszám legfeljebb 30 karakter hosszú lehet.");
        }
        else if (!IsValidPhoneNumber(manufacturer.PhoneNumber))
        {
            errors.Add("A telefonszám formátuma érvénytelen (legalább 6 számjegy és csak számok, +, -, /, (, ) vagy szóköz szerepelhet benne).");
        }

        if (manufacturer.Email is not null)
        {
            if (manufacturer.Email.Length > 120)
            {
                errors.Add("Az e-mail cím legfeljebb 120 karakter hosszú lehet.");
            }
            else if (!IsValidEmail(manufacturer.Email))
            {
                errors.Add("Az e-mail cím formátuma érvénytelen (pl. nev@domain.hu).");
            }
        }

        return errors;
    }

    public static List<string> ValidateProduct(PaintProduct product)
    {
        var errors = new List<string>();

        product.Sku = NormalizeRequired(product.Sku);
        product.ProductName = NormalizeRequired(product.ProductName);
        product.ProductType = NormalizeRequired(product.ProductType);
        product.Color = NormalizeRequired(product.Color);

        if (!IsValidEntityId(product.ManufacturerId))
        {
            errors.Add("Kötelező egy létező gyártót kiválasztani.");
        }

        ValidateRequiredTextField(
            product.Sku,
            30,
            SkuRegex(),
            "A cikkszám kötelező mező.",
            "A cikkszám legfeljebb 30 karakter hosszú lehet.",
            "A cikkszám formátuma érvénytelen (2–30 karakter, betűk, számok és - _ / . jelek).",
            errors);

        ValidateRequiredTextField(
            product.ProductName,
            120,
            ProductNameRegex(),
            "A termék neve kötelező mező.",
            "A termék neve legfeljebb 120 karakter hosszú lehet.",
            "A termék neve érvénytelen karaktereket tartalmaz.",
            errors);

        ValidateRequiredTextField(
            product.ProductType,
            50,
            ProductTypeRegex(),
            "A termék típusa kötelező mező.",
            "A termék típusa legfeljebb 50 karakter hosszú lehet.",
            "A termék típusa érvénytelen karaktereket tartalmaz.",
            errors);

        ValidateRequiredTextField(
            product.Color,
            50,
            ColorRegex(),
            "A szín megadása kötelező.",
            "A szín megnevezése legfeljebb 50 karakter hosszú lehet.",
            "A szín megnevezése érvénytelen karaktereket tartalmaz.",
            errors);

        ValidatePackageLiters(product.PackageLiters, errors);
        ValidatePriceField(product.PurchasePrice, "beszerzési ár", errors);
        ValidatePriceField(product.NetPrice, "nettó ár", errors);
        ValidatePriceField(product.GrossPrice, "bruttó ár", errors);

        if (product.NetPrice > 0m && product.GrossPrice > 0m && product.GrossPrice < product.NetPrice)
        {
            errors.Add("A bruttó ár nem lehet kisebb a nettó árnál.");
        }

        if (product.StockQuantity < 0)
        {
            errors.Add("A raktárkészlet (db) nem lehet negatív szám.");
        }

        return errors;
    }

    public static List<string> ValidateManufacturerSearchFilter(ManufacturerSearchFilter filter)
    {
        var errors = new List<string>();
        ValidateSearchField(filter.Name, "gyártó neve", errors);
        ValidateSearchField(filter.Country, "származási ország", errors);
        ValidateSearchField(filter.ContactPerson, "kapcsolattartó", errors);
        ValidateSearchField(filter.Email, "e-mail cím", errors);
        return errors;
    }

    public static List<string> ValidateProductSearchFilter(ProductSearchFilter filter)
    {
        var errors = new List<string>();
        ValidateSearchField(filter.ProductName, "termék neve", errors);
        ValidateSearchField(filter.ProductType, "termék típusa", errors);
        ValidateSearchField(filter.Color, "szín", errors);
        return errors;
    }

    public static string EscapeLikeText(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        return input
            .Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_")
            .Replace("[", "\\[");
    }

    private static string StripWhitespace(string text)
    {
        return text
            .Trim()
            .Replace(" ", string.Empty)
            .Replace("\u00A0", string.Empty);
    }

    private static void ValidateRequiredTextField(
        string value,
        int maxLength,
        Regex pattern,
        string emptyMessage,
        string maxLengthMessage,
        string invalidFormatMessage,
        List<string> errors)
    {
        if (string.IsNullOrEmpty(value))
        {
            errors.Add(emptyMessage);
        }
        else if (value.Length > maxLength)
        {
            errors.Add(maxLengthMessage);
        }
        else if (!pattern.IsMatch(value))
        {
            errors.Add(invalidFormatMessage);
        }
    }

    private static void ValidatePackageLiters(decimal packageLiters, List<string> errors)
    {
        if (packageLiters <= 0m)
        {
            errors.Add("A kiszerelésnek (L) 0-nál nagyobb számnak kell lennie.");
        }
        else if (packageLiters > MaxPackageLiters)
        {
            errors.Add($"A kiszerelés legfeljebb {MaxPackageLiters:N2} L lehet.");
        }
        else if (!HasAtMostTwoDecimals(packageLiters))
        {
            errors.Add("A kiszerelés legfeljebb 2 tizedesjegyet tartalmazhat.");
        }
    }

    private static void ValidatePriceField(decimal price, string fieldDisplayName, List<string> errors)
    {
        if (price <= 0m)
        {
            errors.Add($"A(z) {fieldDisplayName} értékének 0-nál nagyobb számnak kell lennie.");
        }
        else if (price > MaxPriceHuf)
        {
            errors.Add($"A(z) {fieldDisplayName} értéke legfeljebb {MaxPriceHuf:N2} Ft lehet.");
        }
        else if (!HasAtMostTwoDecimals(price))
        {
            errors.Add($"A(z) {fieldDisplayName} legfeljebb 2 tizedesjegyet tartalmazhat.");
        }
    }

    private static void ValidateSearchField(string? value, string fieldDisplayName, List<string> errors)
    {
        if (!IsValidSearchTerm(value))
        {
            errors.Add($"A(z) {fieldDisplayName} keresési feltétel érvénytelen karaktereket tartalmaz vagy túl hosszú.");
        }
    }
}
