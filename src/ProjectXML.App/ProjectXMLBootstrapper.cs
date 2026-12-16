using System.IO;
using ProjectXML.App.Services;
using ProjectXML.App.ViewModels;
using ProjectXML.App.Views;
using ProjectXML.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ProjectXML.App;

/// <summary>
/// Точка входа компонента для встраивания в CheckControl или другое WPF-приложение.
/// Не использует <see cref="System.Windows.Application"/>, глобальные ресурсы и культуру.
/// </summary>
public static class ProjectXMLBootstrapper
{
    /// <summary>
    /// Создаёт ViewModel компонента, при необходимости инициализируя схему БД.
    /// </summary>
    public static ProjectXMLViewModel CreateViewModel(ProjectXMLOptions? options = null)
    {
        options ??= new ProjectXMLOptions();

        var factory = options.DbContextFactory ?? CreateSqliteFactory(options.DatabasePath);

        if (options.EnsureDatabaseCreated)
        {
            if (options.DbContextFactory is null)
            {
                EnsureDatabaseDirectory(options.DatabasePath);
            }

            using var db = factory.CreateDbContext();
            DbInitializer.Initialize(db, factory, options.SeedDemoOnFirstRun);
        }

        var dialogs = options.DialogService ?? new WpfDialogService();
        return new ProjectXMLViewModel(factory, dialogs, options.DatabasePath, options.SamplesDirectory);
    }

    /// <summary>
    /// Создаёт готовое представление компонента для вставки в контейнер CheckControl
    /// (например, <c>TabItem.Content</c>, <c>ContentControl.Content</c> или <c>Grid.Children</c>).
    /// </summary>
    public static ProjectXMLView CreateView(ProjectXMLOptions? options = null)
    {
        return new ProjectXMLView(CreateViewModel(options));
    }

    private static IDbContextFactory<FiscalDbContext> CreateSqliteFactory(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException(
                "Вами не задан путь к базе данных ProjectXML (ProjectXMLOptions.DatabasePath).",
                nameof(databasePath));
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();

        var dbOptions = new DbContextOptionsBuilder<FiscalDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new FiscalDbContextFactory(dbOptions);
    }

    private static void EnsureDatabaseDirectory(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
