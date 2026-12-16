using System.IO;
using System.Windows;
using System.Windows.Threading;
using ProjectXML.App;

namespace ProjectXML.Host;

/// <summary>
/// Минимальная оболочка для автономного запуска компонента ProjectXML.
/// В CheckControl эту роль выполняет собственная точка входа приложения.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(
                "Непредвиденная ошибка:\n" + args.Exception.Message,
                "ProjectXML",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            var options = new ProjectXMLOptions
            {
                DatabasePath = ProjectXMLOptions.DefaultDatabasePath,
                SamplesDirectory = Path.Combine(AppContext.BaseDirectory, "Samples"),
                EnsureDatabaseCreated = true,
                SeedDemoOnFirstRun = true
            };

            var view = ProjectXMLBootstrapper.CreateView(options);
            var window = new Window
            {
                Title = "ProjectXML — реестр фискальных чеков",
                Width = 1440,
                Height = 880,
                MinWidth = 1180,
                MinHeight = 720,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = view
            };

            MainWindow = window;
            window.Show();

            // Служебный режим для дымового теста: открыть окно и сразу корректно закрыться.
            if (e.Args.Any(arg => string.Equals(arg, "--self-test", StringComparison.OrdinalIgnoreCase)))
            {
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    Shutdown(0);
                };
                timer.Start();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось запустить приложение:\n" + ex,
                "ProjectXML",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
