using Microsoft.EntityFrameworkCore;

namespace ProjectXML.Core.Data;

/// <summary>Фабрика контекстов: каждый запрос/импорт работает со своим короткоживущим DbContext.</summary>
public sealed class FiscalDbContextFactory : IDbContextFactory<FiscalDbContext>
{
    private readonly DbContextOptions<FiscalDbContext> _options;

    public FiscalDbContextFactory(DbContextOptions<FiscalDbContext> options)
    {
        _options = options;
    }

    public FiscalDbContext CreateDbContext() => new(_options);
}
