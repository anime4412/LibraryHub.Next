using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LibraryHub.Web;

public sealed record BookInsightsResult(
    int BookId,
    string BookTitle,
    string StoryHighlights,
    string BookHighlights,
    IReadOnlyList<string> KeyTakeaways,
    string AudienceAndMessage,
    bool PoweredByAi,
    bool FromCache,
    DateTimeOffset GeneratedAt);

public sealed class BookInsightsService(
    LibraryDbContext db,
    IMemoryCache cache,
    IHttpClientFactory httpFactory,
    IConfiguration configuration,
    ILogger<BookInsightsService> logger)
{
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> BookLocks = new();
    private static readonly ConcurrentDictionary<int, DateTimeOffset> LastRefreshByBook = new();
    private static readonly TimeSpan AiCacheTtl = TimeSpan.FromHours(12);
    private static readonly TimeSpan FallbackCacheTtl = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan RefreshCooldown = TimeSpan.FromSeconds(12);

    private sealed record BookInsightContext(
        int Id,
        string Title,
        string AuthorName,
        string CategoryName,
        int PublicationYear,
        int PageCount,
        string Language,
        string? Keywords,
        string Description,
        DateTimeOffset UpdatedAt,
        IReadOnlyList<string> Reviews);

    public async Task<BookInsightsResult?> GetInsightsAsync(
        int bookId,
        bool refresh,
        CancellationToken ct)
    {
        var book = await db.Books.AsNoTracking()
            .Where(x => x.Id == bookId && !x.IsDeleted)
            .Select(x => new
            {
                x.Id,
                x.Title,
                AuthorName = x.Author != null ? x.Author.Name : "Chưa rõ tác giả",
                CategoryName = x.Category != null ? x.Category.Name : "Tổng hợp",
                x.PublicationYear,
                x.PageCount,
                x.Language,
                x.Keywords,
                x.Description,
                x.UpdatedAt
            })
            .SingleOrDefaultAsync(ct);

        if (book is null) return null;

        var cacheKey = $"book-ai-insights:v1:{book.Id}:{book.UpdatedAt.UtcTicks}";
        var now = DateTimeOffset.UtcNow;

        if (!refresh && cache.TryGetValue(cacheKey, out BookInsightsResult? cached) && cached is not null)
            return cached with { FromCache = true };

        if (refresh
            && LastRefreshByBook.TryGetValue(book.Id, out var lastRefresh)
            && now - lastRefresh < RefreshCooldown
            && cache.TryGetValue(cacheKey, out BookInsightsResult? cooldownCached)
            && cooldownCached is not null)
        {
            return cooldownCached with { FromCache = true };
        }

        var gate = BookLocks.GetOrAdd(book.Id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (!refresh && cache.TryGetValue(cacheKey, out cached) && cached is not null)
                return cached with { FromCache = true };

            var reviews = await db.BookRatings.AsNoTracking()
                .Where(x => x.BookId == book.Id && x.Review != null && x.Review != "")
                .OrderByDescending(x => x.UpdatedAt)
                .Take(4)
                .Select(x => x.Review!)
                .ToListAsync(ct);

            var context = new BookInsightContext(
                book.Id,
                book.Title,
                book.AuthorName,
                book.CategoryName,
                book.PublicationYear,
                book.PageCount,
                string.IsNullOrWhiteSpace(book.Language) ? "Tiếng Việt" : book.Language,
                book.Keywords,
                book.Description ?? "",
                book.UpdatedAt,
                reviews);

            var apiKey = configuration["Gemini:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (string.IsNullOrWhiteSpace(apiKey))
                apiKey = Environment.GetEnvironmentVariable("Gemini__ApiKey");

            BookInsightsResult? aiResult = null;
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                aiResult = await GenerateWithGeminiAsync(apiKey.Trim(), context, refresh, ct);
            }

            if (aiResult is not null)
            {
                if (refresh) LastRefreshByBook[book.Id] = DateTimeOffset.UtcNow;
                cache.Set(cacheKey, aiResult, AiCacheTtl);
                return aiResult;
            }

            var fallback = BuildFallback(context);
            cache.Set(cacheKey, fallback, FallbackCacheTtl);
            return fallback;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<BookInsightsResult?> GenerateWithGeminiAsync(
        string apiKey,
        BookInsightContext book,
        bool variedAngle,
        CancellationToken ct)
    {
        var primaryModel = configuration["Gemini:Model"];
        if (string.IsNullOrWhiteSpace(primaryModel)) primaryModel = "gemini-flash-lite-latest";

        var payload = BuildRequestPayload(book, variedAngle);
        var candidateModels = new[] { primaryModel, "gemini-flash-latest" }
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var model in candidateModels)
        {
            var rawJson = await TryCallGeminiAsync(apiKey, model, payload, ct);
            if (string.IsNullOrWhiteSpace(rawJson)) continue;

            var parsed = TryParseInsightsJson(book, rawJson);
            if (parsed is not null) return parsed;
        }

        return null;
    }

    private static string BuildRequestPayload(BookInsightContext book, bool variedAngle)
    {
        var systemInstruction = new StringBuilder();
        systemInstruction.AppendLine("Bạn là biên tập viên điểm sách tinh tế của hệ thống thư viện LibraryHub.");
        systemInstruction.AppendLine("Nhiệm vụ: phân tích sách để trả lời rõ ràng 2 khía cạnh: 'Điểm hay của câu chuyện / nội dung' và 'Điểm hay của cuốn sách'.");
        systemInstruction.AppendLine("Quy tắc bắt buộc:");
        systemInstruction.AppendLine("1. Viết hoàn toàn bằng tiếng Việt tự nhiên, súc tích, giàu giá trị cho người sắp đọc.");
        systemInstruction.AppendLine("2. TUYỆT ĐỐI KHÔNG SPOILER (không tiết lộ cái kết hay nút thắt bất ngờ).");
        systemInstruction.AppendLine("3. Tự thích nghi theo thể loại: nếu là tiểu thuyết/truyện, phân tích mạch truyện, xung đột, nhân vật và không khí tác phẩm; nếu là sách kỹ năng/khoa học/công nghệ, phân tích câu chuyện bối cảnh ra đời, vấn đề cốt lõi và dòng tư duy xuyên suốt.");
        systemInstruction.AppendLine("4. Chỉ trả về duy nhất 1 JSON object hợp lệ (không kèm markdown thừa) với đúng 4 khóa:");
        systemInstruction.AppendLine("   - storyHighlights (string, 2-4 câu): Điểm hay của câu chuyện / nội dung cốt lõi.");
        systemInstruction.AppendLine("   - bookHighlights (string, 2-4 câu): Điểm hay của cuốn sách (văn phong, cấu trúc, cách tiếp cận, giá trị nghệ thuật/chuyên môn).");
        systemInstruction.AppendLine("   - keyTakeaways (string[3]): Đúng 3 gạch đầu dòng ngắn gọn (mỗi ý 10-22 từ) lý giải vì sao nên đọc.");
        systemInstruction.AppendLine("   - audienceAndMessage (string, 2 câu): Đối tượng nên đọc nhất & thông điệp đọng lại.");

        var userPrompt = new StringBuilder();
        userPrompt.AppendLine($"Hãy phân tích tác phẩm sau{(variedAngle ? " theo một góc nhìn mới mẻ và sâu sắc hơn" : "")}:");
        userPrompt.AppendLine($"- Tên sách: {book.Title}");
        userPrompt.AppendLine($"- Tác giả: {book.AuthorName}");
        userPrompt.AppendLine($"- Thể loại: {book.CategoryName}");
        userPrompt.AppendLine($"- Năm xuất bản: {book.PublicationYear} | Số trang: {book.PageCount} | Ngôn ngữ: {book.Language}");
        if (!string.IsNullOrWhiteSpace(book.Keywords))
            userPrompt.AppendLine($"- Từ khóa: {book.Keywords}");
        userPrompt.AppendLine($"- Tóm tắt mô tả trong kho: {book.Description}");
        if (book.Reviews.Count > 0)
        {
            userPrompt.AppendLine("- Nhận xét từ bạn đọc thư viện:");
            foreach (var review in book.Reviews)
                userPrompt.AppendLine($"  * {review}");
        }

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = systemInstruction.ToString() } } },
            contents = new[]
            {
                new { role = "user", parts = new[] { new { text = userPrompt.ToString() } } }
            },
            generationConfig = new
            {
                temperature = variedAngle ? 0.8 : 0.45,
                maxOutputTokens = 768,
                responseMimeType = "application/json"
            }
        };
        return JsonSerializer.Serialize(body);
    }

    private async Task<string?> TryCallGeminiAsync(
        string apiKey,
        string model,
        string jsonPayload,
        CancellationToken ct)
    {
        try
        {
            var client = httpFactory.CreateClient("Gemini");
            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Add("x-goog-api-key", apiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            req.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            using var resp = await client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini insights API returned status {StatusCode} for model {Model}.", (int)resp.StatusCode, model);
                return null;
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                return null;

            if (!candidates[0].TryGetProperty("content", out var contentElement)
                || !contentElement.TryGetProperty("parts", out var parts)
                || parts.ValueKind != JsonValueKind.Array)
                return null;

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("thought", out var isThought) && isThought.ValueKind == JsonValueKind.True)
                    continue;
                if (part.TryGetProperty("text", out var txt))
                    sb.Append(txt.GetString());
            }

            var raw = sb.ToString().Trim();
            return string.IsNullOrWhiteSpace(raw) ? null : raw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (ct.IsCancellationRequested) return null;
            logger.LogWarning("Gemini insights fallback triggered ({ExceptionType}).", ex.GetType().Name);
            return null;
        }
    }

    private static BookInsightsResult? TryParseInsightsJson(BookInsightContext book, string rawText)
    {
        var cleaned = rawText.Trim();
        if (cleaned.StartsWith("```", StringComparison.Ordinal))
        {
            var firstBrace = cleaned.IndexOf('{');
            var lastBrace = cleaned.LastIndexOf('}');
            if (firstBrace < 0 || lastBrace <= firstBrace) return null;
            cleaned = cleaned[firstBrace..(lastBrace + 1)];
        }

        try
        {
            using var doc = JsonDocument.Parse(cleaned);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;

            var story = ReadString(root, "storyHighlights");
            var bookValue = ReadString(root, "bookHighlights");
            var audience = ReadString(root, "audienceAndMessage");

            var takeaways = new List<string>(3);
            if (root.TryGetProperty("keyTakeaways", out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in arr.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String) continue;
                    var text = item.GetString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(text)) takeaways.Add(text);
                    if (takeaways.Count == 3) break;
                }
            }

            if (string.IsNullOrWhiteSpace(story)
                || string.IsNullOrWhiteSpace(bookValue)
                || string.IsNullOrWhiteSpace(audience))
                return null;

            if (takeaways.Count == 0)
            {
                takeaways.Add($"Góc nhìn nổi bật thuộc nhóm {book.CategoryName} của {book.AuthorName}.");
            }

            return new BookInsightsResult(
                book.Id,
                book.Title,
                story,
                bookValue,
                takeaways,
                audience,
                PoweredByAi: true,
                FromCache: false,
                DateTimeOffset.UtcNow);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? (prop.GetString() ?? "").Trim()
            : "";

    private static BookInsightsResult BuildFallback(BookInsightContext book)
    {
        var keywordText = string.IsNullOrWhiteSpace(book.Keywords)
            ? book.CategoryName.ToLowerInvariant()
            : book.Keywords.Trim();

        var storyHighlights =
            $"“{book.Title}” xoay quanh chủ đề {keywordText}: {book.Description} Mạch nội dung dẫn dắt người đọc đi sâu vào vấn đề cốt lõi một cách gãy gọn, không tiết lộ trước kết cục.";

        var bookHighlights =
            $"Được chấp bút bởi {book.AuthorName} (ấn bản {book.PublicationYear}, {book.PageCount} trang, {book.Language}), tác phẩm kết hợp nhịp trình bày chặt chẽ cùng ngôn từ giàu tính gợi mở thuộc mảng {book.CategoryName}.";

        var takeaways = new[]
        {
            $"Chủ đề trọng tâm về {keywordText} được triển khai mạch lạc.",
            $"Phù hợp để đọc chiêm nghiệm hoặc tra cứu kiến thức dài hạn ({book.PageCount} trang).",
            $"Góc nhìn đặc trưng từ tác giả {book.AuthorName} trong chuyên mục {book.CategoryName}."
        };

        var audience =
            $"Phù hợp với bạn đọc yêu thích thể loại {book.CategoryName} và đang tìm kiếm một cuốn sách có chiều sâu để suy ngẫm, mở rộng tư duy sau khi gấp trang.";

        return new BookInsightsResult(
            book.Id,
            book.Title,
            storyHighlights,
            bookHighlights,
            takeaways,
            audience,
            PoweredByAi: false,
            FromCache: false,
            DateTimeOffset.UtcNow);
    }
}
