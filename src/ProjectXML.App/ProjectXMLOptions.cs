using System.IO;
using ProjectXML.App.Services;
using ProjectXML.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ProjectXML.App;

/// <summary>
/// Параметры подключения компонента импорта чеков. Хост-приложение (CheckControl)
/// может переопределить путь к БД, каталог примеров, источник данных и сервис диалогов.
/// Все значения по умолчанию рассчитаны на автономный запуск.
/// </summary>
public sealed class ProjectXMLOptions
{
    /// <summary>Путь к файлу SQLite. Используется также для отображения в строке состояния.</summary>
    public string DatabasePath { get; set; } = DefaultDatabasePath;

    /// <summary>Каталог с примерами файлов для начальной папки диалога импорта.</summary>
    public string SamplesDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "Samples");

    /// <summary>
    /// Создавать схему БД (EnsureCreated) и при необходимости наполнять демо-данными при создании ViewModel.
    /// Установите <c>false</c>, если CheckControl сам управляет схемой и миграциями.
    /// </summary>
    public bool EnsureDatabaseCreated { get; set; } = true;

    /// <summary>
    /// Импортировать демонстрационные пакеты в пустую БД. По умолчанию выключено:
    /// демо-режим включает только автономный демонстрационный хост.
    /// </summary>
    public bool SeedDemoOnFirstRun { get; set; }

    /// <summary>
    /// Готовая фабрика контекста БД (например, из DI CheckControl). Если не задана,
    /// компонент создаёт собственный SQLite-контекст по <see cref="DatabasePath"/>.
    /// </summary>
    public IDbContextFactory<FiscalDbContext>? DbContextFactory { get; set; }

    /// <summary>Реализация диалогов. По умолчанию — стандартные WPF-диалоги.</summary>
    public IDialogService? DialogService { get; set; }

    /// <summary>Путь по умолчанию: %LOCALAPPDATA%\ProjectXML\fiscal.db.</summary>
    public static string DefaultDatabasePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ProjectXML",
        "fiscal.db");
}
