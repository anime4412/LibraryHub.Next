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

    [Fact]
    public async Task CatalogReadCache_MarksOnlyNewlyAddedNonSeedBooksAsNewArrival()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"shelf-new-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);

        var seedPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "SeedData",
            "catalog-seed.json"));
        var ct = TestContext.Current.CancellationToken;
        await InitialCatalogSeeder.SeedFromFileAsync(db, seedPath, ct);

        using var memoryCache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
            new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var catalogCache = new CatalogReadCache(memoryCache);

        var initialSnapshot = await catalogCache.GetSnapshotAsync(db, ct);
        Assert.Equal(32, initialSnapshot.ShelfBooks.Count);
        Assert.All(initialSnapshot.ShelfBooks, b => Assert.False(b.IsNewArrival));

        var category = await db.Categories.FirstAsync(ct);
        var author = await db.Authors.FirstAsync(ct);
        var publisher = await db.Publishers.FirstAsync(ct);
        var shelf = await db.Shelves.FirstAsync(ct);

        db.Books.Add(new Book
        {
            Isbn = "9786049999901",
            Title = "Hành Trình Kiến Tạo Tri Thức 3D",
            PublicationYear = 2026,
            PageCount = 320,
            TotalQuantity = 5,
            AvailableQuantity = 5,
            CategoryId = category.Id,
            AuthorId = author.Id,
            PublisherId = publisher.Id,
            ShelfId = shelf.Id,
            CreatedBy = "admin@library.com",
            Status = BookStatus.Available
        });
        await db.SaveChangesAsync(ct);

        catalogCache.Invalidate();
        var updatedSnapshot = await catalogCache.GetSnapshotAsync(db, ct);

        Assert.Equal(33, updatedSnapshot.ShelfBooks.Count);
        var added = Assert.Single(updatedSnapshot.ShelfBooks, b => b.Isbn == "9786049999901");
        Assert.True(added.IsNewArrival);
        Assert.Equal(1, updatedSnapshot.ShelfBooks.Count(b => b.IsNewArrival));
    }
}
