using ProjectXML.Core.Import;
using Microsoft.EntityFrameworkCore;

namespace ProjectXML.Core.Data;

/// <summary>Создание схемы БД и первичное наполнение демонстрационными данными.</summary>
public static class DbInitializer
{
    /// <summary>Создаёт файл БД и таблицы, если их ещё нет.</summary>
    public static void EnsureSchema(FiscalDbContext db)
    {
        db.Database.EnsureCreated();

        if (db.Database.IsSqlite())
        {
            AddMissingReceiptColumns(db);
        }
    }

    // EnsureCreated не меняет существующие таблицы — добавляем новые колонки вручную.
    private static void AddMissingReceiptColumns(FiscalDbContext db)
    {
        (string Name, string Definition)[] columns =
        {
            ("PaymentType", "TEXT NOT NULL DEFAULT 'Unknown'"),
            ("VatRate", "TEXT NULL"),
            ("PrepaidSum", "TEXT NOT NULL DEFAULT '0.0'"),
            ("CreditSum", "TEXT NOT NULL DEFAULT '0.0'"),
            ("ProvisionSum", "TEXT NOT NULL DEFAULT '0.0'"),
            ("ShiftNumber", "INTEGER NULL"),
            ("NumberInShift", "INTEGER NULL"),
            ("Cashier", "TEXT NULL"),
            ("SettlementAddress", "TEXT NULL"),
            ("SettlementPlace", "TEXT NULL"),
            ("BuyerContact", "TEXT NULL")
        };

        var existing = db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Receipts')")
            .ToList()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, definition) in columns)
        {
            if (!existing.Contains(name))
            {
                var sql = "ALTER TABLE \"Receipts\" ADD COLUMN \"" + name + "\" " + definition;
                db.Database.ExecuteSqlRaw(sql);
            }
        }
    }

    /// <summary>
    /// Создаёт схему и, если база пуста, импортирует демонстрационные пакеты
    /// (CSV, XML и CSV с ошибочными строками).
    /// </summary>
    public static void Initialize(FiscalDbContext db, IDbContextFactory<FiscalDbContext> factory, bool seedDemo = true)
    {
        EnsureSchema(db);

        if (!seedDemo || db.Packages.Any())
        {
            return;
        }

        var generator = new DemoDataGenerator(factory);
        generator.Generate(seed: 42, packageCount: 3, includeInvalidRows: true);
    }
}
