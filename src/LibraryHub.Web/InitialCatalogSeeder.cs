using System.Text.Json;
using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Web;

public static class InitialCatalogSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<LibraryDbContext>();
        if (!db.Database.IsRelational()) return;

        var env = services.GetRequiredService<IWebHostEnvironment>();
        var seedFilePath = Path.Combine(env.ContentRootPath, "SeedData", "catalog-seed.json");
        await SeedFromFileAsync(db, seedFilePath, env.WebRootPath);
    }

    public static Task SeedFromFileAsync(
        LibraryDbContext db,
        string seedFilePath,
        CancellationToken ct = default) =>
        SeedFromFileAsync(db, seedFilePath, webRootPath: null, ct);

    public static async Task SeedFromFileAsync(
        LibraryDbContext db,
        string seedFilePath,
        string? webRootPath,
        CancellationToken ct = default)
    {
        if (!await db.SystemSettings.AnyAsync(ct))
        {
            db.SystemSettings.Add(new SystemSettings
            {
                MaxBorrowBooks = 10,
                BorrowPeriodDays = 14,
                PickupWindowDays = 3,
                MaxExtensionCount = 2,
                MaxExtensionDays = 7,
                LateFeePerDay = 5000m,
                EnableAutoEmailReminders = true,
                DueSoonReminderHours = 48,
                OverdueReminderIntervalDays = 3
            });
            await db.SaveChangesAsync(ct);
        }

        if (!File.Exists(seedFilePath))
            return;

        var json = await File.ReadAllTextAsync(seedFilePath, ct);
        var snapshot = JsonSerializer.Deserialize<CatalogSeedSnapshot>(json, JsonOptions);
        if (snapshot is null)
            return;

        if (!await db.EmployeeStatusOptions.AnyAsync(ct))
        {
            if (snapshot.EmployeeStatusOptions is { Count: > 0 })
            {
                foreach (var opt in snapshot.EmployeeStatusOptions)
                {
                    db.EmployeeStatusOptions.Add(new EmployeeStatusOption
                    {
                        Code = opt.Code,
                        Name = opt.Name,
                        Description = opt.Description,
                        DisplayOrder = opt.DisplayOrder,
                        Status = (EmploymentStatus)opt.Status
                    });
                }
            }
            else
            {
                db.EmployeeStatusOptions.AddRange(
                    new EmployeeStatusOption { Code = "DEMO-WORKING", Name = "Đang làm việc", Description = "Nhân viên đang làm việc bình thường.", DisplayOrder = 10, Status = EmploymentStatus.Working },
                    new EmployeeStatusOption { Code = "DEMO-SUSPENDED", Name = "Tạm đình chỉ", Description = "Tạm ngừng quyền xử lý nghiệp vụ.", DisplayOrder = 30, Status = EmploymentStatus.Suspended },
                    new EmployeeStatusOption { Code = "DEMO-RESIGNED", Name = "Đã nghỉ việc", Description = "Hồ sơ nhân viên đã kết thúc công tác.", DisplayOrder = 40, Status = EmploymentStatus.Resigned });
            }
            await db.SaveChangesAsync(ct);
        }

        if (await db.Books.AnyAsync(ct))
        {
            await SyncSeededLocalMediaPathsAsync(db, snapshot, webRootPath, ct);
            return;
        }

        var categoryMap = new Dictionary<int, Category>();
        var existingCategories = await db.Categories.Where(x => !x.IsDeleted).ToListAsync(ct);
        foreach (var seedCat in snapshot.Categories ?? [])
        {
            var matched = existingCategories.FirstOrDefault(x => string.Equals(x.Name, seedCat.Name, StringComparison.OrdinalIgnoreCase));
            if (matched is null)
            {
                matched = new Category
                {
                    Name = seedCat.Name,
                    Description = seedCat.Description,
                    ImagePath = seedCat.ImagePath
                };
                db.Categories.Add(matched);
                existingCategories.Add(matched);
            }
            categoryMap[seedCat.Id] = matched;
        }

        var authorMap = new Dictionary<int, Author>();
        var existingAuthors = await db.Authors.Where(x => !x.IsDeleted).ToListAsync(ct);
        foreach (var seedAuthor in snapshot.Authors ?? [])
        {
            var matched = existingAuthors.FirstOrDefault(x => string.Equals(x.Name, seedAuthor.Name, StringComparison.OrdinalIgnoreCase));
            if (matched is null)
            {
                matched = new Author
                {
                    Name = seedAuthor.Name,
                    DateOfBirth = seedAuthor.DateOfBirth,
                    Nationality = seedAuthor.Nationality,
                    Biography = seedAuthor.Biography
                };
                db.Authors.Add(matched);
                existingAuthors.Add(matched);
            }
            authorMap[seedAuthor.Id] = matched;
        }

        var publisherMap = new Dictionary<int, Publisher>();
        var existingPublishers = await db.Publishers.Where(x => !x.IsDeleted).ToListAsync(ct);
        foreach (var seedPub in snapshot.Publishers ?? [])
        {
            var matched = existingPublishers.FirstOrDefault(x => string.Equals(x.Name, seedPub.Name, StringComparison.OrdinalIgnoreCase));
            if (matched is null)
            {
                matched = new Publisher
                {
                    Name = seedPub.Name,
                    Address = seedPub.Address,
                    Phone = seedPub.Phone,
                    Email = seedPub.Email,
                    Website = seedPub.Website
                };
                db.Publishers.Add(matched);
                existingPublishers.Add(matched);
            }
            publisherMap[seedPub.Id] = matched;
        }

        var shelfMap = new Dictionary<int, Shelf>();
        var existingShelves = await db.Shelves.Where(x => !x.IsDeleted).ToListAsync(ct);
        foreach (var seedShelf in snapshot.Shelves ?? [])
        {
            var matched = existingShelves.FirstOrDefault(x => string.Equals(x.Code, seedShelf.Code, StringComparison.OrdinalIgnoreCase));
            if (matched is null)
            {
                matched = new Shelf
                {
                    Code = seedShelf.Code,
                    LocationCode = seedShelf.LocationCode,
                    Name = seedShelf.Name,
                    Area = seedShelf.Area,
                    Description = seedShelf.Description,
                    Capacity = seedShelf.Capacity
                };
                db.Shelves.Add(matched);
                existingShelves.Add(matched);
            }
            shelfMap[seedShelf.Id] = matched;
        }

        await db.SaveChangesAsync(ct);

        foreach (var seedBook in snapshot.Books ?? [])
        {
            if (!categoryMap.TryGetValue(seedBook.CategoryId, out var cat)
                || !authorMap.TryGetValue(seedBook.AuthorId, out var author)
                || !publisherMap.TryGetValue(seedBook.PublisherId, out var pub)
                || !shelfMap.TryGetValue(seedBook.ShelfId, out var shelf))
            {
                continue;
            }

            db.Books.Add(new Book
            {
                Isbn = seedBook.Isbn,
                Title = seedBook.Title,
                Description = seedBook.Description,
                Edition = seedBook.Edition,
                Keywords = seedBook.Keywords,
                PublicationYear = seedBook.PublicationYear,
                CreatedBy = seedBook.CreatedBy ?? "InitialCatalogSeeder",
                PageCount = seedBook.PageCount,
                Language = seedBook.Language,
                Price = seedBook.Price,
                TotalQuantity = seedBook.TotalQuantity,
                AvailableQuantity = seedBook.AvailableQuantity,
                MinimumAge = seedBook.MinimumAge,
                CoverImagePath = seedBook.CoverImagePath,
                Status = (BookStatus)seedBook.Status,
                CategoryId = cat.Id,
                AuthorId = author.Id,
                PublisherId = pub.Id,
                ShelfId = shelf.Id
            });
        }

        await db.SaveChangesAsync(ct);
    }

    public static async Task<int> SyncSeededLocalMediaPathsAsync(
        LibraryDbContext db,
        string seedFilePath,
        string? webRootPath,
        CancellationToken ct = default)
    {
        if (!File.Exists(seedFilePath))
            return 0;

        var json = await File.ReadAllTextAsync(seedFilePath, ct);
        var snapshot = JsonSerializer.Deserialize<CatalogSeedSnapshot>(json, JsonOptions);
        if (snapshot is null)
            return 0;

        return await SyncSeededLocalMediaPathsAsync(db, snapshot, webRootPath, ct);
    }

    private static async Task<int> SyncSeededLocalMediaPathsAsync(
        LibraryDbContext db,
        CatalogSeedSnapshot snapshot,
        string? webRootPath,
        CancellationToken ct)
    {
        var updated = 0;

        bool LocalAssetExists(string webPath)
        {
            if (string.IsNullOrWhiteSpace(webRootPath))
                return true;
            var rel = webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            return File.Exists(Path.Combine(webRootPath, rel));
        }

        var seedCategories = (snapshot.Categories ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.ImagePath) && c.ImagePath.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(c => c.Name, c => c.ImagePath!, StringComparer.OrdinalIgnoreCase);

        if (seedCategories.Count > 0)
        {
            var dbCategories = await db.Categories.Where(x => !x.IsDeleted).ToListAsync(ct);
            foreach (var cat in dbCategories)
            {
                if (!seedCategories.TryGetValue(cat.Name, out var webpPath) || !LocalAssetExists(webpPath))
                    continue;

                var oldJpgPath = Path.ChangeExtension(webpPath, ".jpg");
                if (string.IsNullOrWhiteSpace(cat.ImagePath)
                    || string.Equals(cat.ImagePath, oldJpgPath, StringComparison.OrdinalIgnoreCase))
                {
                    cat.ImagePath = webpPath;
                    cat.UpdatedAt = DateTimeOffset.UtcNow;
                    updated++;
                }
            }
        }

        var seedCovers = (snapshot.Books ?? [])
            .Where(b => !string.IsNullOrWhiteSpace(b.Isbn)
                && !string.IsNullOrWhiteSpace(b.CoverImagePath)
                && b.CoverImagePath.StartsWith("/uploads/book-covers/seed-", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(b => b.Isbn, b => b.CoverImagePath!, StringComparer.OrdinalIgnoreCase);

        if (seedCovers.Count > 0)
        {
            var isbns = seedCovers.Keys.ToList();
            var dbBooks = await db.Books
                .Where(x => !x.IsDeleted && isbns.Contains(x.Isbn))
                .ToListAsync(ct);

            foreach (var book in dbBooks)
            {
                if (!seedCovers.TryGetValue(book.Isbn, out var localWebp) || !LocalAssetExists(localWebp))
                    continue;

                if (string.IsNullOrWhiteSpace(book.CoverImagePath)
                    || book.CoverImagePath.StartsWith("https://covers.openlibrary.org/", StringComparison.OrdinalIgnoreCase))
                {
                    book.CoverImagePath = localWebp;
                    book.UpdatedAt = DateTimeOffset.UtcNow;
                    updated++;
                }
            }
        }

        if (updated > 0)
            await db.SaveChangesAsync(ct);

        return updated;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class CatalogSeedSnapshot
    {
        public List<SeedEmployeeStatusOption>? EmployeeStatusOptions { get; set; }
        public List<SeedCategory>? Categories { get; set; }
        public List<SeedAuthor>? Authors { get; set; }
        public List<SeedPublisher>? Publishers { get; set; }
        public List<SeedShelf>? Shelves { get; set; }
        public List<SeedBook>? Books { get; set; }
    }

    private sealed class SeedEmployeeStatusOption
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public int Status { get; set; }
    }

    private sealed class SeedCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public string? ImagePath { get; set; }
    }

    private sealed class SeedAuthor
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public DateOnly? DateOfBirth { get; set; }
        public string? Nationality { get; set; }
        public string? Biography { get; set; }
    }

    private sealed class SeedPublisher
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Website { get; set; }
    }

    private sealed class SeedShelf
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string? LocationCode { get; set; }
        public string Name { get; set; } = "";
        public string? Area { get; set; }
        public string? Description { get; set; }
        public int Capacity { get; set; }
    }

    private sealed class SeedBook
    {
        public string Isbn { get; set; } = "";
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public string? Edition { get; set; }
        public string? Keywords { get; set; }
        public int PublicationYear { get; set; }
        public string? CreatedBy { get; set; }
        public int PageCount { get; set; }
        public string? Language { get; set; }
        public decimal Price { get; set; }
        public int TotalQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public int MinimumAge { get; set; }
        public string? CoverImagePath { get; set; }
        public int Status { get; set; }
        public int CategoryId { get; set; }
        public int AuthorId { get; set; }
        public int PublisherId { get; set; }
        public int ShelfId { get; set; }
    }
}
