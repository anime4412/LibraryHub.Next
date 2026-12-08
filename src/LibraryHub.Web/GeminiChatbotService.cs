using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using LibraryHub.Application;
using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Web;

public sealed record ChatTurn(string Role, string Text);

public sealed record ChatbotBookCard(
    int Id,
    string Title,
    string Author,
    string Category,
    int AvailableQuantity,
    string? CoverImagePath);

public sealed record AiChatbotReply(
    string Answer,
    IReadOnlyList<string> SuggestedActions,
    IReadOnlyList<ChatbotBookCard> Books,
    bool PoweredByAi);

public sealed partial class GeminiChatbotService(
    LibraryDbContext db,
    CatalogReadCache catalogCache,
    IHttpClientFactory httpFactory,
    IConfiguration configuration,
    IChatbotService ruleFallback,
    ILogger<GeminiChatbotService> logger)
{
    [GeneratedRegex(@"/books/(\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex BookLinkPattern();

    public async Task<AiChatbotReply> ReplyAsync(
        string question,
        IReadOnlyList<ChatTurn>? history,
        int? readerId,
        CancellationToken ct,
        int? currentBookId = null)
    {
        var cleanQuestion = (question ?? string.Empty).Trim();
        var fallback = ruleFallback.Reply(cleanQuestion);

        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);
        var settings = snapshot.Settings;
        var matchedCards = FindRelevantBooks(snapshot.ShelfBooks, cleanQuestion);
        var currentBook = currentBookId is > 0
            ? snapshot.ShelfBooks.FirstOrDefault(x => x.Id == currentBookId.Value)
            : null;
        var readerSummary = await BuildReaderSummaryAsync(readerId, ct);

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new AiChatbotReply(
                BuildFallbackAnswer(fallback.Answer, matchedCards),
                MergeSuggestedActions(cleanQuestion, fallback.SuggestedActions, matchedCards),
                matchedCards,
                PoweredByAi: false);
        }

        var primaryModel = configuration["Gemini:Model"];
        if (string.IsNullOrWhiteSpace(primaryModel)) primaryModel = "gemini-flash-lite-latest";

        var systemPrompt = BuildSystemInstruction(settings, readerSummary, snapshot, matchedCards, currentBook);
        var payload = BuildRequestPayload(systemPrompt, cleanQuestion, history);

        var candidateModels = new[] { primaryModel, "gemini-flash-latest" }
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var model in candidateModels)
        {
            var answer = await TryCallGeminiAsync(apiKey, model, payload, ct);
            if (!string.IsNullOrWhiteSpace(answer))
            {
                var cards = ResolveReplyCards(answer, snapshot.ShelfBooks, matchedCards, currentBook);
                return new AiChatbotReply(
                    answer,
                    MergeSuggestedActions(cleanQuestion, fallback.SuggestedActions, cards),
                    cards,
                    PoweredByAi: true);
            }
        }

        return new AiChatbotReply(
            BuildFallbackAnswer(fallback.Answer, matchedCards),
            MergeSuggestedActions(cleanQuestion, fallback.SuggestedActions, matchedCards),
            matchedCards,
            PoweredByAi: false);
    }

    private string? ResolveApiKey()
    {
        var key = configuration["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(key))
            key = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            key = Environment.GetEnvironmentVariable("Gemini__ApiKey");
        return string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    }

    private static IReadOnlyList<ChatbotBookCard> ResolveReplyCards(
        string answer,
        IReadOnlyList<IndexedBookSearchEntry> allBooks,
        IReadOnlyList<ChatbotBookCard> keywordCards,
        IndexedBookSearchEntry? currentBook)
    {
        var mentionedIds = new List<int>();
        foreach (Match match in BookLinkPattern().Matches(answer))
        {
            if (int.TryParse(match.Groups[1].Value, out var id) && !mentionedIds.Contains(id))
                mentionedIds.Add(id);
        }

        if (mentionedIds.Count > 0)
        {
            var byId = allBooks.ToDictionary(x => x.Id);
            var resolved = mentionedIds
                .Where(byId.ContainsKey)
                .Select(id => ToCard(byId[id]))
                .Take(4)
                .ToList();
            if (resolved.Count > 0) return resolved;
        }

        if (keywordCards.Count > 0) return keywordCards;
        if (currentBook is not null && answer.Contains(currentBook.Title, StringComparison.OrdinalIgnoreCase))
            return [ToCard(currentBook)];

        return [];
    }

    private static ChatbotBookCard ToCard(IndexedBookSearchEntry b) =>
        new(b.Id, b.Title, b.AuthorName, b.CategoryName, b.AvailableQuantity, b.CoverImagePath);

    private static IReadOnlyList<ChatbotBookCard> FindRelevantBooks(
        IReadOnlyList<IndexedBookSearchEntry> candidates,
        string query)
    {
        if (candidates.Count == 0) return [];

        var (normQuery, queryTokens) = SmartSearchHelper.PrepareQuery(query);
        var scored = candidates
            .Select(b => (Item: b, Score: SmartSearchHelper.ScoreIndexedBook(b, normQuery, queryTokens)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Item.AvailableQuantity > 0)
            .ThenByDescending(x => x.Item.ViewCount)
            .Take(4)
            .Select(x => ToCard(x.Item))
            .ToList();

        if (scored.Count > 0) return scored;

        var wantsRecommendation = normQuery.Contains("goi y") || normQuery.Contains("hay") || normQuery.Contains("sach")
            || normQuery.Contains("doc gi") || normQuery.Contains("noi bat") || normQuery.Contains("de xuat");
        if (!wantsRecommendation) return [];

        return candidates
            .Where(x => x.AvailableQuantity > 0)
            .OrderByDescending(x => x.ViewCount)
            .Take(4)
            .Select(ToCard)
            .ToList();
    }

    private async Task<string?> BuildReaderSummaryAsync(int? readerId, CancellationToken ct)
    {
        if (!readerId.HasValue) return null;
        var reader = await db.Readers.AsNoTracking()
            .Where(x => x.Id == readerId.Value && !x.IsDeleted)
            .Select(x => new { x.Id, x.FullName, x.MaxBorrowBooks, x.ExpiresOn })
            .SingleOrDefaultAsync(ct);
        if (reader is null) return null;

        var borrowCounts = await db.BorrowSlips.AsNoTracking()
            .Where(x => x.ReaderId == reader.Id
                && (x.Status == BorrowStatus.PendingApproval
                    || x.Status == BorrowStatus.ApprovedAwaitingPickup
                    || x.Status == BorrowStatus.Borrowing
                    || x.Status == BorrowStatus.Overdue
                    || x.Status == BorrowStatus.PendingExtension))
            .GroupBy(x => x.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var activeBorrows = borrowCounts.Sum(x => x.Count);
        var overdueCount = borrowCounts.Where(x => x.Key == BorrowStatus.Overdue).Sum(x => x.Count);
        var unpaidFines = await db.Fines.AsNoTracking()
            .Where(x => x.ReaderId == reader.Id
                && (x.Status == FineStatus.Unpaid || x.Status == FineStatus.PartiallyPaid))
            .Select(x => x.Amount - x.PaidAmount)
            .SumAsync(ct);

        return $"Độc giả đang đăng nhập: {reader.FullName} | Hạn thẻ: {reader.ExpiresOn:dd/MM/yyyy} | Giới hạn mượn: {reader.MaxBorrowBooks} cuốn | Phiếu đang mở: {activeBorrows} (Quá hạn: {overdueCount}) | Tiền phạt chưa thanh toán: {unpaidFines:N0}đ.";
    }

    private static string BuildSystemInstruction(
        SystemSettings settings,
        string? readerSummary,
        CatalogReadSnapshot snapshot,
        IReadOnlyList<ChatbotBookCard> matchedBooks,
        IndexedBookSearchEntry? currentBook)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Bạn là Trợ lý Thư viện AI thông minh, ấm áp và am hiểu sách của hệ thống LibraryHub.");
        sb.AppendLine("Phong cách trả lời:");
        sb.AppendLine("- Trò chuyện tự nhiên, linh hoạt bằng tiếng Việt, tuyệt đối KHÔNG trả lời máy móc hay lặp lại một câu khuôn mẫu cố định.");
        sb.AppendLine("- Có thể trò chuyện thoải mái, tư vấn sách theo tâm trạng/mục tiêu học tập, nêu điểm hay của câu chuyện và điểm hay của cuốn sách (KHÔNG spoiler cái kết), so sánh sách hoặc giải đáp quy định thư viện.");
        sb.AppendLine("- Khi nhắc tới sách có trong kho LibraryHub, hãy gắn link markdown dạng [Tên sách](/books/ID) để độc giả bấm mở ngay. Không bịa sách không có trong danh mục kho khi nói là 'hiện có trong thư viện'.");
        sb.AppendLine("- Các đường dẫn thật của web: / (Trang chủ), /catalog (Kho sách), /me/cart (Giỏ mượn), /me/borrows (Phiếu mượn), /me/reservations (Đặt trước), /me/fines (Khoản phạt), /support (Hỗ trợ nhân viên).");
        sb.AppendLine();
        sb.AppendLine("Quy định thư viện hiện hành:");
        sb.AppendLine($"- Số sách mượn tối đa: {settings.MaxBorrowBooks} cuốn | Thời hạn mượn: {settings.BorrowPeriodDays} ngày | Hạn đến nhận sau khi duyệt: {settings.PickupWindowDays} ngày.");
        sb.AppendLine($"- Gia hạn tối đa: {settings.MaxExtensionCount} lần (mỗi lần tối đa {settings.MaxExtensionDays} ngày) | Phí trả trễ: {settings.LateFeePerDay:N0}đ/ngày/cuốn.");

        if (!string.IsNullOrWhiteSpace(readerSummary))
        {
            sb.AppendLine();
            sb.AppendLine(readerSummary);
        }

        if (currentBook is not null)
        {
            sb.AppendLine();
            sb.AppendLine($"Độc giả hiện đang mở trang chi tiết của cuốn: \"{currentBook.Title}\" (/books/{currentBook.Id}) | Tác giả: {currentBook.AuthorName} | Thể loại: {currentBook.CategoryName} | Năm: {currentBook.PublicationYear} | {currentBook.PageCount} trang | Còn sẵn: {currentBook.AvailableQuantity} cuốn.");
            if (!string.IsNullOrWhiteSpace(currentBook.Description))
                sb.AppendLine($"Mô tả sách đang xem: {currentBook.Description}");
        }

        if (snapshot.ShelfBooks.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine($"Danh mục sách hiện có trong kho LibraryHub ({snapshot.ShelfBooks.Count} cuốn):");
            foreach (var b in snapshot.ShelfBooks.Take(45))
            {
                sb.AppendLine($"- [ID:{b.Id}] \"{b.Title}\" — {b.AuthorName} | {b.CategoryName} | Năm {b.PublicationYear} | Còn {b.AvailableQuantity} cuốn | Link: /books/{b.Id}");
            }
        }
        else if (matchedBooks.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Các sách phù hợp:");
            foreach (var book in matchedBooks)
                sb.AppendLine($"- \"{book.Title}\" — {book.Author} | {book.Category} | Còn {book.AvailableQuantity} cuốn | Link: /books/{book.Id}");
        }

        return sb.ToString();
    }

    private static string BuildRequestPayload(
        string systemInstruction,
        string question,
        IReadOnlyList<ChatTurn>? history)
    {
        var contents = new List<object>();
        string? lastRole = null;

        if (history is not null)
        {
            foreach (var turn in history.TakeLast(8))
            {
                if (string.IsNullOrWhiteSpace(turn.Text)) continue;
                var role = string.Equals(turn.Role, "model", StringComparison.OrdinalIgnoreCase)
                    ? "model"
                    : "user";

                if (contents.Count == 0 && role == "model")
                    continue;
                if (role == lastRole)
                    continue;

                var safeText = turn.Text.Length > 1000 ? turn.Text[..1000] : turn.Text;
                contents.Add(new { role, parts = new[] { new { text = safeText } } });
                lastRole = role;
            }
        }

        if (lastRole == "user" && contents.Count > 0)
            contents.RemoveAt(contents.Count - 1);

        contents.Add(new { role = "user", parts = new[] { new { text = question } } });

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = systemInstruction } } },
            contents,
            generationConfig = new
            {
                temperature = 0.7,
                maxOutputTokens = 768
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
                logger.LogWarning("Gemini API returned status {StatusCode} for model {Model}.", (int)resp.StatusCode, model);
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
            var textBuilder = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("thought", out var isThought) && isThought.ValueKind == JsonValueKind.True)
                    continue;
                if (part.TryGetProperty("text", out var txt))
                    textBuilder.Append(txt.GetString());
            }
            var result = textBuilder.ToString().Trim();
            return string.IsNullOrWhiteSpace(result) ? null : result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (ct.IsCancellationRequested) return null;
            logger.LogWarning("Gemini chatbot request fallback triggered ({ExceptionType}).", ex.GetType().Name);
            return null;
        }
    }

    private static string BuildFallbackAnswer(string baseAnswer, IReadOnlyList<ChatbotBookCard> books) =>
        books.Count > 0
            ? $"Mình tìm thấy {books.Count} đầu sách phù hợp trong kho bên dưới. Ngoài ra: {baseAnswer}"
            : baseAnswer;

    private static IReadOnlyList<string> MergeSuggestedActions(
        string question,
        IReadOnlyList<string> baseActions,
        IReadOnlyList<ChatbotBookCard> books)
    {
        var list = new List<string>();
        var q = SmartSearchHelper.Normalize(question);
        if (q.Contains("muon") || q.Contains("gio")) list.Add("/me/cart");
        if (q.Contains("phieu") || q.Contains("han") || q.Contains("tra")) list.Add("/me/borrows");
        if (q.Contains("dat truoc") || q.Contains("cho")) list.Add("/me/reservations");
        if (q.Contains("phat") || q.Contains("tien")) list.Add("/me/fines");
        foreach (var act in baseActions)
        {
            if (!list.Contains(act, StringComparer.OrdinalIgnoreCase))
                list.Add(act);
        }
        if (books.Count == 0 && !list.Contains("/#catalog", StringComparer.OrdinalIgnoreCase))
            list.Add("/#catalog");
        return list.Take(3).ToList();
    }
}
