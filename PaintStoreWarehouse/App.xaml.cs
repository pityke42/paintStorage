using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using PaintStoreWarehouse.Configuration;
using PaintStoreWarehouse.Data;
using PaintStoreWarehouse.Validation;
using PaintStoreWarehouse.Views;

namespace PaintStoreWarehouse;

public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        ConfigureHungarianCulture();
        DispatcherUnhandledException += App_DispatcherUnhandledException;

        AppConfigurationService.InitializeDataDirectory();

        var configurationService = new AppConfigurationService();
        var repository = new WarehouseRepository(configurationService);

        bool isTestMode = e.Args.Any(InputValidator.IsTestModeArgument);

        Window startupWindow = isTestMode
            ? new RefactorTestWindow(repository)
            : new MainWindow(repository);

        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow = startupWindow;
        startupWindow.Show();
    }

    private static void ConfigureHungarianCulture()
    {
        var hungarianCulture = new CultureInfo("hu-HU");
        Thread.CurrentThread.CurrentCulture = hungarianCulture;
        Thread.CurrentThread.CurrentUICulture = hungarianCulture;
        CultureInfo.DefaultThreadCurrentCulture = hungarianCulture;
        CultureInfo.DefaultThreadCurrentUICulture = hungarianCulture;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(hungarianCulture.IetfLanguageTag)));
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Váratlan hiba történt az alkalmazás futása közben:\n\n{e.Exception.Message}",
            "Alkalmazáshiba",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
