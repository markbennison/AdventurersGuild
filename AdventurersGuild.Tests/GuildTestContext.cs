using System.Security.Claims;
using AdventurersGuild.Data;
using AdventurersGuild.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AdventurersGuild.Tests;

internal sealed class GuildTestContext : IAsyncDisposable
{
    private readonly SqliteConnection connection;
    private readonly DbContextOptions<ApplicationDbContext> options;

    public GuildTestContext(bool authenticated = true, bool guildmaster = true)
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        using var db = CreateContext();
        db.Database.EnsureCreated();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "test-user"),
            new(ClaimTypes.Name, "test@example.test")
        };
        if (guildmaster)
            claims.Add(new Claim(ClaimTypes.Role, GuildRoles.Guildmaster));
        var identity = authenticated ? new ClaimsIdentity(claims, "Test") : new ClaimsIdentity();
        AuthenticationStateProvider = new TestAuthenticationStateProvider(new ClaimsPrincipal(identity));
        Service = new GuildService(new TestDbContextFactory(options), AuthenticationStateProvider);
    }

    public TestAuthenticationStateProvider AuthenticationStateProvider { get; }
    public GuildService Service { get; }

    public ApplicationDbContext CreateContext() => new(options);

    public async Task<T> InDatabaseAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        await using var db = CreateContext();
        return await action(db);
    }

    public async Task ExecuteInDatabaseAsync(Func<ApplicationDbContext, Task> action)
    {
        await using var db = CreateContext();
        await action(db);
    }

    public async ValueTask DisposeAsync() => await connection.DisposeAsync();
}

internal sealed class TestDbContextFactory(DbContextOptions<ApplicationDbContext> options) : IDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext() => new(options);
    public Task<ApplicationDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
}

internal sealed class TestAuthenticationStateProvider(ClaimsPrincipal principal) : AuthenticationStateProvider
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(principal));
}
