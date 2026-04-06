using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data;

namespace TimeClock.Tests.TestHelpers;

public static class DbContextFactory
{
    /// <summary>Creates a fresh in-memory AppDbContext. Each call gets an isolated DB.</summary>
    public static AppDbContext Create(string? name = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
