using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using LibraryHub.Web;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LibraryHub.UnitTests;

public sealed class OnlinePostgresTests
{
    [Fact]
    public void NormalizeConnectionString_ParsesNeonUriWithChannelBindingAndEncodedPassword()
    {
        var raw = "postgresql://neondb_owner:p%40ss%23123@ep-cool-moon-a1.ap-southeast-1.aws.neon.tech:5432/librarydb?sslmode=require&channel_binding=require";

        var normalized = PostgresConnectionHelper.NormalizeConnectionString(raw);
        var builder = new Npgsql.NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal("ep-cool-moon-a1.ap-southeast-1.aws.neon.tech", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("librarydb", builder.Database);
        Assert.Equal("neondb_owner", builder.Username);
        Assert.Equal("p@ss#123", builder.Password);
        Assert.Equal(Npgsql.SslMode.Require, builder.SslMode);
        Assert.Equal(Npgsql.ChannelBinding.Require, builder.ChannelBinding);
    }

    [Fact]
    public void NormalizeConnectionString_DefaultsRemoteHostToSslRequire()
    {
        var raw = "postgres://user:secret@db.example.com/neondb";

        var normalized = PostgresConnectionHelper.NormalizeConnectionString(raw);
        var builder = new Npgsql.NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal(Npgsql.SslMode.Require, builder.SslMode);
    }

    [Fact]
    public async Task InitialCatalogSeeder_SeedsBundledCatalogAndIsIdempotent()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"online-seed-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);

        var seedPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "SeedData",
            "catalog-seed.json"));

        Assert.True(File.Exists(seedPath), $"Seed file missing at {seedPath}");

        var ct = TestContext.Current.CancellationToken;
        await InitialCatalogSeeder.SeedFromFileAsync(db, seedPath, ct);
        await InitialCatalogSeeder.SeedFromFileAsync(db, seedPath, ct);

        Assert.Equal(1, await db.SystemSettings.CountAsync(ct));
        Assert.Equal(8, await db.Categories.CountAsync(ct));
        Assert.Equal(32, await db.Books.CountAsync(ct));
        Assert.True(await db.Books.AllAsync(b => b.CategoryId > 0 && b.AuthorId > 0 && b.PublisherId > 0 && b.ShelfId > 0, ct));
    }
}
