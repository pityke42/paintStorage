using System;
using System.IO;
using PaintStoreWarehouse.Validation;
using Microsoft.Extensions.Configuration;

namespace PaintStoreWarehouse.Configuration;

public class AppConfigurationService
{
    public const string ConfigurationFileName = "appsetting.json";
    public const string ConnectionStringKey = "FestekboltDb";

    private static readonly string RelativeDatabasePath = Path.Combine("Database", "Festekbolt.mdf");

    public static string InitializeDataDirectory()
    {
        string baseDirectory = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string selectedDirectory = baseDirectory;

        if (!File.Exists(Path.Combine(baseDirectory, RelativeDatabasePath)))
        {
            string currentDirectory = Environment.CurrentDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (File.Exists(Path.Combine(currentDirectory, RelativeDatabasePath)))
            {
                selectedDirectory = currentDirectory;
            }
        }

        AppDomain.CurrentDomain.SetData("DataDirectory", selectedDirectory);
        return selectedDirectory;
    }

    public string ResolveConfigurationDirectory()
    {
        string baseDirectory = AppContext.BaseDirectory;
        if (File.Exists(Path.Combine(baseDirectory, ConfigurationFileName)))
        {
            return baseDirectory;
        }

        string currentDirectory = Environment.CurrentDirectory;
        if (File.Exists(Path.Combine(currentDirectory, ConfigurationFileName)))
        {
            return currentDirectory;
        }

        throw new FileNotFoundException(
            $"A kötelező '{ConfigurationFileName}' konfigurációs fájl nem található sem az alkalmazás mappájában ({baseDirectory}), sem az aktuális munkakönyvtárban ({currentDirectory}).",
            ConfigurationFileName);
    }

    public string GetConfigurationFilePath()
    {
        return Path.Combine(ResolveConfigurationDirectory(), ConfigurationFileName);
    }

    public string LoadConnectionString()
    {
        string baseDirectory = ResolveConfigurationDirectory();
        IConfigurationRoot configuration = BuildConfiguration(baseDirectory);

        string? connectionString = configuration.GetConnectionString(ConnectionStringKey);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"A '{ConfigurationFileName}' fájlban hiányzik vagy üres a 'ConnectionStrings:{ConnectionStringKey}' kapcsolati sztring.");
        }

        if (!InputValidator.IsValidConnectionString(connectionString))
        {
            throw new InvalidOperationException(
                $"A '{ConfigurationFileName}' fájlban megadott '{ConnectionStringKey}' kapcsolati sztring formátuma érvénytelen.");
        }

        return connectionString;
    }

    private static IConfigurationRoot BuildConfiguration(string baseDirectory)
    {
        try
        {
            return new ConfigurationBuilder()
                .SetBasePath(baseDirectory)
                .AddJsonFile(ConfigurationFileName, optional: false, reloadOnChange: false)
                .Build();
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                $"A '{ConfigurationFileName}' fájl hibás JSON formátumú, ezért nem olvasható be. Részlet: {ex.Message}",
                ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Nem sikerült beolvasni a '{ConfigurationFileName}' konfigurációs fájlt. Részlet: {ex.Message}",
                ex);
        }
    }
}
