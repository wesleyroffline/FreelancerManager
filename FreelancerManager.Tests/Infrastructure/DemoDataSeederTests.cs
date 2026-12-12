using FluentAssertions;
using FreelancerManager.Application.Interfaces.Security;
using FreelancerManager.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FreelancerManager.Tests.Infrastructure;

public sealed class DemoDataSeederTests
{
    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hash:{password}";
        public bool Verify(string password, string passwordHash)
            => passwordHash == $"hash:{password}";
    }

    private static FreelancerManagerDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<FreelancerManagerDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new FreelancerManagerDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public async Task SeedAsync_WhenConfigured_CreatesDemoUserWithFictionalData()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        await using var db = CreateDb(connection);

        await DemoDataSeeder.SeedAsync(
            db, new FakePasswordHasher(), "demo@example.com", "demo-password");

        var user = await db.Users.SingleAsync();
        user.Email.Should().Be("demo@example.com");
        user.PasswordHash.Should().Be("hash:demo-password");
        (await db.Clients.CountAsync(c => c.UserId == user.Id)).Should().Be(3);
        (await db.Contracts.CountAsync()).Should().Be(4);
        (await db.Receipts.CountAsync()).Should().Be(3);
    }

    [Fact]
    public async Task SeedAsync_RunTwice_IsIdempotent()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        await using var db = CreateDb(connection);
        var hasher = new FakePasswordHasher();

        await DemoDataSeeder.SeedAsync(db, hasher, "demo@example.com", "demo-password");
        await DemoDataSeeder.SeedAsync(db, hasher, "demo@example.com", "demo-password");

        (await db.Users.CountAsync()).Should().Be(1);
        (await db.Clients.CountAsync()).Should().Be(3);
        (await db.Contracts.CountAsync()).Should().Be(4);
        (await db.Receipts.CountAsync()).Should().Be(3);
    }

    [Fact]
    public async Task SeedAsync_WhenNotConfigured_DoesNothing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        await using var db = CreateDb(connection);

        await DemoDataSeeder.SeedAsync(db, new FakePasswordHasher(), null, null);
        await DemoDataSeeder.SeedAsync(db, new FakePasswordHasher(), "demo@example.com", "  ");

        (await db.Users.CountAsync()).Should().Be(0);
        (await db.Clients.CountAsync()).Should().Be(0);
    }
}
