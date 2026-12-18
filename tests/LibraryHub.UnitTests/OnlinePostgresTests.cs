using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using LibraryHub.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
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

    [Fact]
    public void ExtractAnswerAndFollowUps_StripsFollowUpMarkerAndExtractsUpToThreePrompts()
    {
        var raw = """
            Bạn có thể thử cuốn **A Gentle Reminder** để thư giãn nhé.

            [FOLLOWUPS: Cuốn này dài bao nhiêu trang? | Còn bản mượn không? | Gợi ý thêm sách chữa lành khác]
            """;

        var (cleanAnswer, followUps) = GeminiChatbotService.ExtractAnswerAndFollowUps(raw);

        Assert.Equal("Bạn có thể thử cuốn **A Gentle Reminder** để thư giãn nhé.", cleanAnswer);
        Assert.Equal(3, followUps.Count);
        Assert.Equal("Cuốn này dài bao nhiêu trang?", followUps[0]);
        Assert.Equal("Còn bản mượn không?", followUps[1]);
        Assert.Equal("Gợi ý thêm sách chữa lành khác", followUps[2]);
    }

    [Fact]
    public async Task GeminiChatbotService_WithoutApiKey_ReturnsRetryableErrorWithoutCannedFallback()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"chatbot-nokey-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);
        using var memoryCache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
            new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var catalogCache = new CatalogReadCache(memoryCache);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Gemini:ApiKey"] = "" })
            .Build();

        var service = new GeminiChatbotService(
            db,
            catalogCache,
            new StubHttpClientFactory(),
            config,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<GeminiChatbotService>.Instance);

        var ct = TestContext.Current.CancellationToken;
        var reply = await service.ReplyAsync("Gợi ý sách hay", null, null, ct);

        Assert.False(reply.PoweredByAi);
        Assert.True(reply.IsError);
        Assert.True(reply.Retryable);
        Assert.Empty(reply.Books);
        Assert.Contains("Thử lại", reply.Answer);
    }

    [Fact]
    public async Task GeminiChatbotService_BuildReaderSummary_IncludesBorrowedBooksFinesFavoritesAndReputation()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"chatbot-reader-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);

        var category = new Category { Name = "Lập trình" };
        var author = new Author { Name = "Robert C. Martin" };
        var publisher = new Publisher { Name = "NXB Trẻ" };
        var shelf = new Shelf { Code = "A1", Name = "Kệ A1", Capacity = 50 };
        var reader = new Reader
        {
            UserAccountId = Guid.NewGuid(),
            ReaderCode = "DG-999",
            FullName = "Nguyễn Văn Test",
            Email = "reader-test@example.com",
            RegisteredOn = new DateOnly(2025, 1, 1),
            ExpiresOn = new DateOnly(2027, 1, 1),
            ConsecutiveLoginDays = 5,
            MaxBorrowBooks = 10
        };
        db.AddRange(category, author, publisher, shelf, reader);
        var ct = TestContext.Current.CancellationToken;
        await db.SaveChangesAsync(ct);

        var borrowedBook = new Book
        {
            Isbn = "9780132350884",
            Title = "Clean Code Thực Chiến",
            CategoryId = category.Id,
            AuthorId = author.Id,
            PublisherId = publisher.Id,
            ShelfId = shelf.Id,
            TotalQuantity = 5,
            AvailableQuantity = 4
        };
        var favBook = new Book
        {
            Isbn = "9780201616224",
            Title = "The Pragmatic Programmer",
            CategoryId = category.Id,
            AuthorId = author.Id,
            PublisherId = publisher.Id,
            ShelfId = shelf.Id,
            TotalQuantity = 4,
            AvailableQuantity = 4
        };
        db.Books.AddRange(borrowedBook, favBook);
        await db.SaveChangesAsync(ct);

        var slip = new BorrowSlip
        {
            Code = "PM-TEST-01",
            ReaderId = reader.Id,
            TotalBooks = 1,
            RequestedAt = DateTimeOffset.UtcNow.AddDays(-3),
            BorrowedAt = DateTimeOffset.UtcNow.AddDays(-2),
            DueAt = DateTimeOffset.UtcNow.AddDays(5),
            Status = BorrowStatus.Borrowing,
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            Details =
            [
                new BorrowDetail
                {
                    BookId = borrowedBook.Id,
                    Quantity = 1,
                    ReturnedQuantity = 0,
                    DueAt = DateTimeOffset.UtcNow.AddDays(5)
                }
            ]
        };
        db.BorrowSlips.Add(slip);
        db.BookFavorites.Add(new BookFavorite { BookId = favBook.Id, ReaderId = reader.Id });
        await db.SaveChangesAsync(ct);

        db.Fines.Add(new Fine
        {
            Code = "PH-TEST-01",
            BorrowSlipId = slip.Id,
            ReaderId = reader.Id,
            Type = FineType.Late,
            Amount = 15000m,
            PaidAmount = 0m,
            Reason = "Trả trễ 3 ngày",
            Status = FineStatus.Unpaid
        });
        await db.SaveChangesAsync(ct);

        using var memoryCache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
            new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var catalogCache = new CatalogReadCache(memoryCache);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var service = new GeminiChatbotService(
            db,
            catalogCache,
            new StubHttpClientFactory(),
            config,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<GeminiChatbotService>.Instance);

        var summary = await service.BuildReaderSummaryAsync(reader.Id, ct);

        Assert.NotNull(summary);
        Assert.Contains("Nguyễn Văn Test", summary);
        Assert.Contains("85/100", summary); // 90 + 5*2 - 0 - 15 = 85
        Assert.Contains("Clean Code Thực Chiến", summary);
        Assert.Contains("15,000đ", summary);
        Assert.Contains("The Pragmatic Programmer", summary);
    }

    [Fact]
    public async Task CatalogReadCache_PopulatesBooksByIdAndRatingsByBookId()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"cache-books-ratings-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);

        var seedPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "SeedData",
            "catalog-seed.json"));
        var ct = TestContext.Current.CancellationToken;
        await InitialCatalogSeeder.SeedFromFileAsync(db, seedPath, ct);

        var book = await db.Books.FirstAsync(ct);
        db.BookRatings.AddRange(
            new BookRating { BookId = book.Id, ReaderId = 1, Stars = 5 },
            new BookRating { BookId = book.Id, ReaderId = 2, Stars = 4 });
        await db.SaveChangesAsync(ct);

        using var memoryCache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
            new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var catalogCache = new CatalogReadCache(memoryCache);

        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);

        Assert.Equal(32, snapshot.BooksById.Count);
        Assert.True(snapshot.BooksById.TryGetValue(book.Id, out var cachedBook));
        Assert.NotNull(cachedBook.Author);
        Assert.NotNull(cachedBook.Category);
        Assert.Equal(4.5m, snapshot.RatingsByBookId[book.Id]);
    }

    [Fact]
    public async Task InitialCatalogSeeder_SyncSeededLocalMediaPaths_MigratesOpenLibraryWithoutOverwritingCustomCovers()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"media-sync-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);

        var seedPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "SeedData",
            "catalog-seed.json"));
        var ct = TestContext.Current.CancellationToken;
        await InitialCatalogSeeder.SeedFromFileAsync(db, seedPath, ct);

        var firstTwo = await db.Books.OrderBy(b => b.Id).Take(2).ToListAsync(ct);
        firstTwo[0].CoverImagePath = "https://covers.openlibrary.org/b/id/12345-L.jpg?default=false";
        firstTwo[1].CoverImagePath = "/uploads/book-covers/custom-admin-cover.png";

        var firstCat = await db.Categories.FirstAsync(c => c.ImagePath != null, ct);
        firstCat.ImagePath = Path.ChangeExtension(firstCat.ImagePath!, ".jpg");
        await db.SaveChangesAsync(ct);

        var updated = await InitialCatalogSeeder.SyncSeededLocalMediaPathsAsync(db, seedPath, webRootPath: null, ct);

        Assert.True(updated >= 2);
        var refreshed0 = await db.Books.SingleAsync(b => b.Id == firstTwo[0].Id, ct);
        var refreshed1 = await db.Books.SingleAsync(b => b.Id == firstTwo[1].Id, ct);
        var refreshedCat = await db.Categories.SingleAsync(c => c.Id == firstCat.Id, ct);

        Assert.StartsWith("/uploads/book-covers/seed-", refreshed0.CoverImagePath);
        Assert.Equal("/uploads/book-covers/custom-admin-cover.png", refreshed1.CoverImagePath);
        Assert.EndsWith(".webp", refreshedCat.ImagePath);
    }

    [Fact]
    public void HelpController_RedirectsToBlog()
    {
        var controller = new LibraryHub.Web.Controllers.HelpController();
        var result = controller.Index();
        var redirect = Assert.IsType<Microsoft.AspNetCore.Mvc.RedirectResult>(result);
        Assert.Equal("/blog", redirect.Url);
    }

    [Fact]
    public async Task BlogPosts_KeepChatRoomsIsolatedAndSoftDeleteMessagesCleanly()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"blog-rooms-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);
        var ct = TestContext.Current.CancellationToken;

        var accountA = Guid.NewGuid();
        var accountB = Guid.NewGuid();
        var postA = new BlogPost
        {
            AuthorAccountId = accountA,
            AuthorDisplayName = "Lê Phú An",
            AuthorRoleLabel = "Độc giả",
            Topic = "Review sách",
            Title = "Review Dune bản mới",
            Content = "Một cuốn khoa học viễn tưởng rất đáng đọc tại thư viện."
        };
        var postB = new BlogPost
        {
            AuthorAccountId = accountB,
            AuthorDisplayName = "Lê Văn Hùng",
            AuthorRoleLabel = "Thủ thư",
            Topic = "Thảo luận",
            Title = "Góc đọc cuối tuần",
            Content = "Mọi người cuối tuần này đang đọc thể loại nào cùng chia sẻ nhé."
        };
        db.BlogPosts.AddRange(postA, postB);
        await db.SaveChangesAsync(ct);

        var msgA1 = new BlogChatMessage
        {
            BlogPostId = postA.Id,
            SenderAccountId = accountA,
            SenderDisplayName = "Lê Phú An",
            SenderRoleLabel = "Độc giả",
            Content = "Ai đọc xong chương 1 chưa?"
        };
        var msgB1 = new BlogChatMessage
        {
            BlogPostId = postB.Id,
            SenderAccountId = accountB,
            SenderDisplayName = "Lê Văn Hùng",
            SenderRoleLabel = "Thủ thư",
            Content = "Phòng B đang thảo luận sách kỹ năng."
        };
        db.BlogChatMessages.AddRange(msgA1, msgB1);
        postA.MessageCount = 1;
        postB.MessageCount = 1;
        await db.SaveChangesAsync(ct);

        var postAMessages = await db.BlogChatMessages.AsNoTracking()
            .Where(m => m.BlogPostId == postA.Id && !m.IsDeleted)
            .ToListAsync(ct);
        var postBMessages = await db.BlogChatMessages.AsNoTracking()
            .Where(m => m.BlogPostId == postB.Id && !m.IsDeleted)
            .ToListAsync(ct);

        Assert.Single(postAMessages);
        Assert.Equal("Ai đọc xong chương 1 chưa?", postAMessages[0].Content);
        Assert.Single(postBMessages);
        Assert.Equal("Phòng B đang thảo luận sách kỹ năng.", postBMessages[0].Content);

        msgA1.IsDeleted = true;
        msgA1.DeletedAt = DateTimeOffset.UtcNow;
        postA.MessageCount = Math.Max(0, postA.MessageCount - 1);
        await db.SaveChangesAsync(ct);

        Assert.Empty(await db.BlogChatMessages.Where(m => m.BlogPostId == postA.Id && !m.IsDeleted).ToListAsync(ct));
        Assert.Equal(0, postA.MessageCount);
        Assert.Equal(1, postB.MessageCount);
    }

    [Fact]
    public async Task BlogPostLikes_TrackUserLikedCollectionAndIncrementLikeCount()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"blog-likes-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);
        var ct = TestContext.Current.CancellationToken;

        var readerId = Guid.NewGuid();
        db.Users.Add(new LibraryUser
        {
            Id = readerId,
            UserName = "reader@library.com",
            Email = "reader@library.com",
            DisplayName = "Lê Phú An",
            AccountKind = AccountKind.Reader
        });
        var post = new BlogPost
        {
            AuthorAccountId = readerId,
            AuthorDisplayName = "Lê Phú An",
            AuthorRoleLabel = "Độc giả",
            Topic = "Review sách",
            Title = "Review cuốn sách yêu thích",
            Content = "Nội dung review chi tiết cho cộng đồng đọc sách.",
            LikeCount = 12
        };
        db.BlogPosts.Add(post);
        await db.SaveChangesAsync(ct);

        db.BlogPostLikes.Add(new BlogPostLike { BlogPostId = post.Id, AccountId = readerId });
        post.LikeCount += 1;
        await db.SaveChangesAsync(ct);

        var likedPostIds = await db.BlogPostLikes.AsNoTracking()
            .Where(l => l.AccountId == readerId)
            .Select(l => l.BlogPostId)
            .ToListAsync(ct);
        var likerNames = await (from l in db.BlogPostLikes.AsNoTracking()
                                join u in db.Users.AsNoTracking() on l.AccountId equals u.Id
                                where l.BlogPostId == post.Id
                                select u.DisplayName).ToListAsync(ct);

        Assert.Equal(13, post.LikeCount);
        Assert.Single(likedPostIds);
        Assert.Equal(post.Id, likedPostIds[0]);
        Assert.Equal(["Lê Phú An"], likerNames);
    }

    [Fact]
    public async Task GeminiChatbotService_AnalyzeCatalogQuery_StrictlyMatchesInitialLetterAndAvoidsPolicyBookSpam()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"chatbot-query-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);

        var seedPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "SeedData", "catalog-seed.json"));
        var ct = TestContext.Current.CancellationToken;
        await InitialCatalogSeeder.SeedFromFileAsync(db, seedPath, ct);

        using var memoryCache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
            new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var catalogCache = new CatalogReadCache(memoryCache);
        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);

        var dResult = GeminiChatbotService.AnalyzeCatalogQuery(
            snapshot.ShelfBooks,
            snapshot.Categories,
            "tìm tôi 4 cuốn sách chữ cái đầu là chữ D");

        Assert.True(dResult.IsStrictConstraint);
        Assert.Equal(4, dResult.RequestedLimit);
        Assert.Equal(4, dResult.MatchedBooks.Count);
        Assert.All(dResult.MatchedBooks, b => Assert.StartsWith("D", b.Title, StringComparison.OrdinalIgnoreCase));

        var zResult = GeminiChatbotService.AnalyzeCatalogQuery(
            snapshot.ShelfBooks,
            snapshot.Categories,
            "tìm sách bắt đầu bằng chữ Z");

        Assert.True(zResult.IsStrictConstraint);
        Assert.Empty(zResult.MatchedBooks);

        var policyResult = GeminiChatbotService.AnalyzeCatalogQuery(
            snapshot.ShelfBooks,
            snapshot.Categories,
            "tôi bị mất sách thì đền bù sao?");

        Assert.False(policyResult.IsBookDiscoveryQuery);
        Assert.Empty(policyResult.MatchedBooks);
    }

    [Fact]
    public async Task GeminiChatbotService_ResolveReplyCards_UsesOnlyMentionedBooksAndDoesNotSpamRandomBooks()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"chatbot-cards-{Guid.NewGuid():N}")
            .Options;
        await using var db = new LibraryDbContext(options);

        var seedPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "SeedData", "catalog-seed.json"));
        var ct = TestContext.Current.CancellationToken;
        await InitialCatalogSeeder.SeedFromFileAsync(db, seedPath, ct);

        using var memoryCache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
            new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var catalogCache = new CatalogReadCache(memoryCache);
        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);

        var policyCards = GeminiChatbotService.ResolveReplyCards(
            "Theo quy định, nếu bạn làm mất sách thì sẽ đền bù 100% giá bìa niêm yết của cuốn sách đó.",
            snapshot.ShelfBooks,
            currentBook: null,
            question: "tôi bị mất sách thì đền bù sao?");
        Assert.Empty(policyCards);

        var titleMentionCards = GeminiChatbotService.ResolveReplyCards(
            "Bạn có thể tham khảo **Diary of a Wimpy Kid** và **Death's End** đang có sẵn trong kho.",
            snapshot.ShelfBooks,
            currentBook: null,
            question: "tìm sách chữ D");
        Assert.Equal(2, titleMentionCards.Count);
        Assert.Equal("Diary of a Wimpy Kid", titleMentionCards[0].Title);
        Assert.Equal("Death's End", titleMentionCards[1].Title);

        var (typoClean, typoFollowUps) = GeminiChatbotService.ExtractAnswerAndFollowUps(
            "Đây là 4 cuốn sách bắt đầu bằng chữ D.\n\n[FOLLOWPS: Câu 1 | Câu 2]");
        Assert.Equal("Đây là 4 cuốn sách bắt đầu bằng chữ D.", typoClean);
        Assert.Equal(["Câu 1", "Câu 2"], typoFollowUps);
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
