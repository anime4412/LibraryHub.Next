using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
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
    bool PoweredByAi,
    IReadOnlyList<string>? FollowUps = null,
    bool IsError = false,
    bool Retryable = false);

public sealed record AiChatStreamEvent(
    string Type,
    string? Text = null,
    AiChatbotReply? Reply = null);

public sealed partial class GeminiChatbotService(
    LibraryDbContext db,
    CatalogReadCache catalogCache,
    IHttpClientFactory httpFactory,
    IConfiguration configuration,
    ILogger<GeminiChatbotService> logger)
{
    private const string FollowUpMarkerPrefix = "[FOLLOWUPS";
    private const int StreamHoldbackLength = 28;
    private static readonly int[] RetryDelaysMs = [600, 1400];

    [GeneratedRegex(@"/books/(\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex BookLinkPattern();

    [GeneratedRegex(@"\s*\[FOLLOWUPS\s*:\s*([^\r\n\]]*)\]?\s*$", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex FollowUpBlockPattern();

    public async Task<AiChatbotReply> ReplyAsync(
        string question,
        IReadOnlyList<ChatTurn>? history,
        int? readerId,
        CancellationToken ct,
        int? currentBookId = null)
    {
        var cleanQuestion = (question ?? string.Empty).Trim();
        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);
        var matchedCards = FindRelevantBooks(snapshot.ShelfBooks, cleanQuestion);
        var currentBook = currentBookId is > 0
            ? snapshot.ShelfBooks.FirstOrDefault(x => x.Id == currentBookId.Value)
            : null;
        var readerSummary = await BuildReaderSummaryAsync(readerId, ct);

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
            return BuildAiUnavailableReply(readerId.HasValue);

        var systemPrompt = BuildSystemInstruction(snapshot.Settings, readerSummary, snapshot, matchedCards, currentBook);
        var payload = BuildRequestPayload(systemPrompt, cleanQuestion, history);

        foreach (var model in ResolveCandidateModels())
        {
            var rawAnswer = await TryCallGeminiWithRetryAsync(apiKey, model, payload, ct);
            if (!string.IsNullOrWhiteSpace(rawAnswer))
                return BuildSuccessReply(rawAnswer, cleanQuestion, snapshot.ShelfBooks, matchedCards, currentBook, readerId.HasValue);
        }

        return BuildAiUnavailableReply(readerId.HasValue);
    }

    public async IAsyncEnumerable<AiChatStreamEvent> StreamReplyAsync(
        string question,
        IReadOnlyList<ChatTurn>? history,
        int? readerId,
        [EnumeratorCancellation] CancellationToken ct,
        int? currentBookId = null)
    {
        var cleanQuestion = (question ?? string.Empty).Trim();
        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);
        var matchedCards = FindRelevantBooks(snapshot.ShelfBooks, cleanQuestion);
        var currentBook = currentBookId is > 0
            ? snapshot.ShelfBooks.FirstOrDefault(x => x.Id == currentBookId.Value)
            : null;
        var readerSummary = await BuildReaderSummaryAsync(readerId, ct);

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            yield return new AiChatStreamEvent("error", Reply: BuildAiUnavailableReply(readerId.HasValue));
            yield break;
        }

        var systemPrompt = BuildSystemInstruction(snapshot.Settings, readerSummary, snapshot, matchedCards, currentBook);
        var payload = BuildRequestPayload(systemPrompt, cleanQuestion, history);

        var fullTextBuilder = new StringBuilder();
        var emittedLength = 0;
        var suppressStreamingDeltas = false;
        var completed = false;

        foreach (var model in ResolveCandidateModels())
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                if (attempt > 0)
                    await Task.Delay(RetryDelaysMs[attempt - 1], ct);

                var outcome = await OpenGeminiStreamAsync(apiKey, model, payload, ct);
                if (outcome.Response is null)
                {
                    if (!outcome.ShouldRetry)
                        break;
                    continue;
                }

                using var response = outcome.Response;
                var streamFailedBeforeOutput = false;

                await using (var stream = await response.Content.ReadAsStreamAsync(ct))
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    while (!ct.IsCancellationRequested)
                    {
                        string? line;
                        try
                        {
                            line = await reader.ReadLineAsync(ct);
                        }
                        catch (Exception ex) when (!ct.IsCancellationRequested && (ex is IOException or HttpRequestException or TaskCanceledException))
                        {
                            logger.LogWarning("Gemini SSE stream interrupted on model {Model} attempt {Attempt} ({ExceptionType}).", model, attempt + 1, ex.GetType().Name);
                            streamFailedBeforeOutput = emittedLength == 0 && fullTextBuilder.Length == 0;
                            break;
                        }

                        if (line is null)
                            break;
                        if (!line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                            continue;

                        var data = line[5..].Trim();
                        if (string.IsNullOrWhiteSpace(data) || string.Equals(data, "[DONE]", StringComparison.Ordinal))
                            continue;

                        var chunk = ExtractTextFromGeminiPayload(data);
                        if (string.IsNullOrEmpty(chunk))
                            continue;

                        fullTextBuilder.Append(chunk);
                        if (suppressStreamingDeltas)
                            continue;

                        var currentFull = fullTextBuilder.ToString();
                        var markerIdx = currentFull.IndexOf(FollowUpMarkerPrefix, emittedLength, StringComparison.OrdinalIgnoreCase);
                        if (markerIdx >= 0)
                        {
                            if (markerIdx > emittedLength)
                            {
                                var tailBeforeMarker = currentFull[emittedLength..markerIdx].TrimEnd();
                                if (tailBeforeMarker.Length > 0)
                                    yield return new AiChatStreamEvent("delta", Text: tailBeforeMarker);
                                emittedLength = markerIdx;
                            }
                            suppressStreamingDeltas = true;
                            continue;
                        }

                        var safeEnd = currentFull.Length - StreamHoldbackLength;
                        if (safeEnd > emittedLength)
                        {
                            var safeSlice = currentFull[emittedLength..safeEnd];
                            emittedLength = safeEnd;
                            yield return new AiChatStreamEvent("delta", Text: safeSlice);
                        }
                    }
                }

                if (fullTextBuilder.Length > 0)
                {
                    completed = true;
                    break;
                }

                if (!streamFailedBeforeOutput)
                    break;
            }

            if (completed)
                break;
        }

        if (!completed)
        {
            yield return new AiChatStreamEvent("error", Reply: BuildAiUnavailableReply(readerId.HasValue));
            yield break;
        }

        var rawAnswer = fullTextBuilder.ToString();
        var (cleanAnswer, followUps) = ExtractAnswerAndFollowUps(rawAnswer);
        if (!suppressStreamingDeltas && cleanAnswer.Length > emittedLength)
        {
            var finalDelta = cleanAnswer[emittedLength..];
            if (finalDelta.Length > 0)
                yield return new AiChatStreamEvent("delta", Text: finalDelta);
        }

        var reply = BuildSuccessReply(cleanAnswer, followUps, cleanQuestion, snapshot.ShelfBooks, matchedCards, currentBook, readerId.HasValue);
        yield return new AiChatStreamEvent("done", Reply: reply);
    }

    public static (string CleanAnswer, IReadOnlyList<string> FollowUps) ExtractAnswerAndFollowUps(string rawText)
    {
        var text = (rawText ?? string.Empty).Trim();
        if (text.Length == 0)
            return (string.Empty, []);

        var match = FollowUpBlockPattern().Match(text);
        if (!match.Success)
        {
            var fallbackIdx = text.LastIndexOf(FollowUpMarkerPrefix, StringComparison.OrdinalIgnoreCase);
            if (fallbackIdx >= 0)
            {
                var before = text[..fallbackIdx].TrimEnd();
                var rawList = text[fallbackIdx..];
                var colonIdx = rawList.IndexOf(':');
                var items = colonIdx >= 0
                    ? ParseFollowUpItems(rawList[(colonIdx + 1)..].TrimEnd(']', ' ', '\r', '\n'))
                    : [];
                return (before, items);
            }
            return (text, []);
        }

        var clean = text[..match.Index].TrimEnd();
        var followUps = ParseFollowUpItems(match.Groups[1].Value);
        return (clean, followUps);
    }

    public async Task<string?> BuildReaderSummaryAsync(int? readerId, CancellationToken ct)
    {
        if (!readerId.HasValue) return null;

        var reader = await db.Readers.AsNoTracking()
            .Where(x => x.Id == readerId.Value && !x.IsDeleted)
            .Select(x => new
            {
                x.Id,
                x.FullName,
                x.ReaderCode,
                x.MaxBorrowBooks,
                x.ExpiresOn,
                x.ConsecutiveLoginDays
            })
            .SingleOrDefaultAsync(ct);
        if (reader is null) return null;

        var activeSlips = await db.BorrowSlips.AsNoTracking()
            .Where(x => x.ReaderId == reader.Id
                && (x.Status == BorrowStatus.PendingApproval
                    || x.Status == BorrowStatus.ApprovedAwaitingPickup
                    || x.Status == BorrowStatus.Borrowing
                    || x.Status == BorrowStatus.Overdue
                    || x.Status == BorrowStatus.PendingExtension))
            .OrderByDescending(x => x.RequestedAt)
            .Select(x => new
            {
                x.Code,
                x.Status,
                x.DueAt,
                Details = x.Details.Select(d => new
                {
                    Title = d.Book != null ? d.Book.Title : $"Sách #{d.BookId}",
                    Remaining = d.Quantity - d.ReturnedQuantity,
                    d.DueAt
                }).ToList()
            })
            .Take(6)
            .ToListAsync(ct);

        var overdueCount = activeSlips.Count(x => x.Status == BorrowStatus.Overdue);

        var unpaidFineItems = await db.Fines.AsNoTracking()
            .Where(x => x.ReaderId == reader.Id
                && (x.Status == FineStatus.Unpaid || x.Status == FineStatus.PartiallyPaid))
            .Select(x => new
            {
                x.Code,
                x.Type,
                Remaining = x.Amount - x.PaidAmount,
                x.Reason
            })
            .ToListAsync(ct);
        var unpaidTotal = unpaidFineItems.Sum(x => x.Remaining);

        var activeReservations = await (
            from r in db.Reservations.AsNoTracking()
            join b in db.Books.AsNoTracking() on r.BookId equals b.Id
            where r.ReaderId == reader.Id
                && (r.Status == ReservationStatus.Waiting
                    || r.Status == ReservationStatus.ReadyToBorrow
                    || r.Status == ReservationStatus.Approved)
            orderby r.ReservedAt descending
            select new { b.Title, r.Status, r.ExpiresAt })
            .Take(5)
            .ToListAsync(ct);

        var favoriteTitles = await (
            from f in db.BookFavorites.AsNoTracking()
            join b in db.Books.AsNoTracking() on f.BookId equals b.Id
            where f.ReaderId == reader.Id && !b.IsDeleted
            orderby f.CreatedAt descending
            select b.Title)
            .Take(6)
            .ToListAsync(ct);

        var reputationScore = Math.Clamp(
            90 + reader.ConsecutiveLoginDays * 2 - overdueCount * 15 - (unpaidTotal > 0 ? 15 : 0),
            20,
            100);

        var sb = new StringBuilder();
        sb.AppendLine($"HỒ SƠ ĐỘC GIẢ ĐANG ĐĂNG NHẬP: {reader.FullName} (Mã thẻ: {reader.ReaderCode})");
        sb.AppendLine($"- Hiệu lực thẻ: {reader.ExpiresOn:dd/MM/yyyy} | Hạn mức mượn tối đa: {reader.MaxBorrowBooks} cuốn | Chuỗi đọc liên tiếp: {reader.ConsecutiveLoginDays} ngày");
        sb.AppendLine($"- Điểm uy tín hiện tại: {reputationScore}/100 (công thức: 90 + 2×chuỗi ngày - 15×phiếu quá hạn - 15 nếu còn nợ phạt, giới hạn 20–100)");

        if (activeSlips.Count == 0)
        {
            sb.AppendLine("- Phiếu mượn đang mở: Không có.");
        }
        else
        {
            sb.AppendLine($"- Phiếu mượn đang mở ({activeSlips.Count} phiếu, quá hạn {overdueCount}):");
            foreach (var slip in activeSlips)
            {
                var booksText = string.Join(", ", slip.Details.Select(d => $"{d.Title} (x{Math.Max(1, d.Remaining)})"));
                var due = slip.Details.Select(d => d.DueAt).FirstOrDefault(d => d.HasValue) ?? slip.DueAt;
                var dueText = due.HasValue ? $" | Hạn trả: {due.Value.ToLocalTime():dd/MM/yyyy}" : string.Empty;
                sb.AppendLine($"  * {slip.Code} [{slip.Status.ToVietnamese()}]{dueText}: {booksText}");
            }
        }

        if (unpaidFineItems.Count == 0)
        {
            sb.AppendLine("- Tiền phạt chưa thanh toán: 0đ (hồ sơ sạch).");
        }
        else
        {
            sb.AppendLine($"- Tiền phạt chưa thanh toán ({unpaidFineItems.Count} khoản, tổng {unpaidTotal:N0}đ):");
            foreach (var fine in unpaidFineItems.Take(4))
                sb.AppendLine($"  * {fine.Code} ({fine.Type.ToVietnamese()}): còn {fine.Remaining:N0}đ — {fine.Reason ?? "Phí phạt thư viện"}");
        }

        if (activeReservations.Count > 0)
        {
            sb.AppendLine("- Sách đang đặt trước:");
            foreach (var res in activeReservations)
                sb.AppendLine($"  * {res.Title} [{res.Status.ToVietnamese()}]");
        }

        if (favoriteTitles.Count > 0)
            sb.AppendLine($"- Sách yêu thích gần đây: {string.Join(", ", favoriteTitles)}.");

        return sb.ToString();
    }

    private IEnumerable<string> ResolveCandidateModels()
    {
        var primaryModel = configuration["Gemini:Model"];
        if (string.IsNullOrWhiteSpace(primaryModel))
            primaryModel = "gemini-flash-lite-latest";

        return new[] { primaryModel, "gemini-flash-latest" }
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase);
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

    private AiChatbotReply BuildSuccessReply(
        string rawAnswer,
        string question,
        IReadOnlyList<IndexedBookSearchEntry> allBooks,
        IReadOnlyList<ChatbotBookCard> matchedCards,
        IndexedBookSearchEntry? currentBook,
        bool isReaderAuthenticated)
    {
        var (cleanAnswer, followUps) = ExtractAnswerAndFollowUps(rawAnswer);
        return BuildSuccessReply(cleanAnswer, followUps, question, allBooks, matchedCards, currentBook, isReaderAuthenticated);
    }

    private AiChatbotReply BuildSuccessReply(
        string cleanAnswer,
        IReadOnlyList<string> followUps,
        string question,
        IReadOnlyList<IndexedBookSearchEntry> allBooks,
        IReadOnlyList<ChatbotBookCard> matchedCards,
        IndexedBookSearchEntry? currentBook,
        bool isReaderAuthenticated)
    {
        var cards = ResolveReplyCards(cleanAnswer, allBooks, matchedCards, currentBook);
        var actions = BuildSuggestedActions(question, cards, isReaderAuthenticated);
        return new AiChatbotReply(cleanAnswer, actions, cards, PoweredByAi: true, FollowUps: followUps);
    }

    private static AiChatbotReply BuildAiUnavailableReply(bool isReaderAuthenticated) =>
        new(
            "Trợ lý AI Gemini hiện đang tạm quá tải hoặc chưa thể kết nối. Bạn hãy bấm **Thử lại** sau vài giây, hoặc bấm **Yêu cầu hỗ trợ** để nhắn trực tiếp cho nhân viên thư viện nhé.",
            isReaderAuthenticated ? ["/support", "/#catalog"] : ["/support", "/login"],
            [],
            PoweredByAi: false,
            FollowUps: [],
            IsError: true,
            Retryable: true);

    private static IReadOnlyList<string> ParseFollowUpItems(string raw) =>
        raw.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.Trim().Trim('"', '\'', '`', '-', '*', ' '))
            .Where(x => x.Length is >= 3 and <= 85)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();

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

    private static string BuildSystemInstruction(
        SystemSettings settings,
        string? readerSummary,
        CatalogReadSnapshot snapshot,
        IReadOnlyList<ChatbotBookCard> matchedBooks,
        IndexedBookSearchEntry? currentBook)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Bạn là Trợ lý Thư viện AI thông minh, ấm áp, tinh tế và am hiểu sách của LibraryHub.");
        sb.AppendLine("Nguyên tắc trò chuyện:");
        sb.AppendLine("- Trò chuyện tự nhiên, sâu sắc bằng tiếng Việt như một người bạn mê đọc sách thực thụ. Tuyệt đối KHÔNG trả lời máy móc hay lặp lại câu khuôn mẫu cố định.");
        sb.AppendLine("- Có thể trò chuyện cởi mở về tâm trạng, mục tiêu học tập, gợi ý sách hay kể cả tác phẩm nổi tiếng ngoài kho; nhưng luôn ưu tiên giới thiệu sách THẬT đang có trong kho LibraryHub bên dưới nếu phù hợp.");
        sb.AppendLine("- Chỉ nêu tên sách là 'có sẵn trong thư viện' nếu sách đó có trong danh mục kho bên dưới. Khi nhắc sách trong kho, LUÔN gắn link Markdown dạng [Tên sách](/books/ID) để độc giả bấm xem hoặc thêm vào giỏ mượn ngay.");
        sb.AppendLine("- KHÔNG tiết lộ cái kết (spoiler). Trình bày rõ ràng với in đậm (**...**) hoặc gạch đầu dòng ngắn gọn dễ đọc trên khung chat nhỏ.");
        sb.AppendLine("- Các đường dẫn thật của hệ thống: / (Trang chủ), /catalog (Kho sách), /me (Tổng quan độc giả & điểm uy tín), /me/cart (Giỏ mượn), /me/borrows (Phiếu mượn), /me/reservations (Đặt trước), /me/fines (Khoản phạt), /support (Hỗ trợ nhân viên).");
        sb.AppendLine("- BẮT BUỘC ở dòng cuối cùng của mỗi câu trả lời, thêm đúng 1 dòng theo mẫu sau để giao diện tạo nút gợi ý hỏi tiếp (không nhắc giải thích thẻ này trong lời đáp):");
        sb.AppendLine("  [FOLLOWUPS: Câu hỏi ngắn 1 | Câu hỏi ngắn 2 | Câu hỏi ngắn 3]");
        sb.AppendLine();
        sb.AppendLine("Quy định thư viện hiện hành:");
        sb.AppendLine($"- Số sách mượn tối đa: {settings.MaxBorrowBooks} cuốn | Thời hạn mượn: {settings.BorrowPeriodDays} ngày | Hạn đến nhận sau khi duyệt: {settings.PickupWindowDays} ngày.");
        sb.AppendLine($"- Gia hạn tối đa: {settings.MaxExtensionCount} lần (mỗi lần tối đa {settings.MaxExtensionDays} ngày) | Phí trả trễ: {settings.LateFeePerDay:N0}đ/ngày/cuốn.");

        if (!string.IsNullOrWhiteSpace(readerSummary))
        {
            sb.AppendLine();
            sb.AppendLine(readerSummary);
        }
        else
        {
            sb.AppendLine();
            sb.AppendLine("Trạng thái người dùng: Khách chưa đăng nhập (nếu họ hỏi phiếu mượn, điểm uy tín hay tiền phạt cá nhân, hãy hướng dẫn nhẹ nhàng bấm [Đăng nhập](/login)).");
        }

        if (currentBook is not null)
        {
            sb.AppendLine();
            sb.AppendLine($"Độc giả đang xem trang chi tiết của cuốn: \"{currentBook.Title}\" (/books/{currentBook.Id}) | Tác giả: {currentBook.AuthorName} | Thể loại: {currentBook.CategoryName} | Năm: {currentBook.PublicationYear} | {currentBook.PageCount} trang | Còn sẵn: {currentBook.AvailableQuantity} cuốn.");
            if (!string.IsNullOrWhiteSpace(currentBook.Description))
                sb.AppendLine($"Mô tả cuốn đang xem: {currentBook.Description}");
        }

        if (snapshot.ShelfBooks.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine($"Danh mục sách hiện có trong kho LibraryHub ({snapshot.ShelfBooks.Count} cuốn):");
            foreach (var b in snapshot.ShelfBooks.Take(60))
            {
                var desc = string.IsNullOrWhiteSpace(b.Description)
                    ? string.Empty
                    : $" | Mô tả: {(b.Description.Length > 140 ? b.Description[..140] + "…" : b.Description)}";
                sb.AppendLine($"- [ID:{b.Id}] \"{b.Title}\" — {b.AuthorName} | {b.CategoryName} | Năm {b.PublicationYear} | Còn {b.AvailableQuantity} cuốn | Link: /books/{b.Id}{desc}");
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
            foreach (var turn in history.TakeLast(14))
            {
                if (string.IsNullOrWhiteSpace(turn.Text)) continue;
                var role = string.Equals(turn.Role, "model", StringComparison.OrdinalIgnoreCase)
                    ? "model"
                    : "user";

                if (contents.Count == 0 && role == "model")
                    continue;
                if (role == lastRole)
                    continue;

                var safeText = turn.Text.Length > 1200 ? turn.Text[..1200] : turn.Text;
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
                temperature = 0.75,
                maxOutputTokens = 1024
            }
        };
        return JsonSerializer.Serialize(body);
    }

    private async Task<string?> TryCallGeminiWithRetryAsync(
        string apiKey,
        string model,
        string jsonPayload,
        CancellationToken ct)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            if (attempt > 0)
                await Task.Delay(RetryDelaysMs[attempt - 1], ct);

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
                    logger.LogWarning("Gemini API returned status {StatusCode} for model {Model} (attempt {Attempt}).", (int)resp.StatusCode, model, attempt + 1);
                    if (IsTransientStatus(resp.StatusCode))
                        continue;
                    return null;
                }

                await using var stream = await resp.Content.ReadAsStreamAsync(ct);
                var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                var result = ExtractTextFromGeminiDocument(json).Trim();
                return string.IsNullOrWhiteSpace(result) ? null : result;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                if (ct.IsCancellationRequested) return null;
                logger.LogWarning("Gemini request error on model {Model} attempt {Attempt} ({ExceptionType}).", model, attempt + 1, ex.GetType().Name);
            }
        }
        return null;
    }

    private async Task<(HttpResponseMessage? Response, bool ShouldRetry)> OpenGeminiStreamAsync(
        string apiKey,
        string model,
        string jsonPayload,
        CancellationToken ct)
    {
        try
        {
            var client = httpFactory.CreateClient("Gemini");
            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:streamGenerateContent?alt=sse";
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Add("x-goog-api-key", apiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            req.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var status = resp.StatusCode;
                resp.Dispose();
                logger.LogWarning("Gemini SSE returned status {StatusCode} for model {Model}.", (int)status, model);
                return (null, IsTransientStatus(status));
            }
            return (resp, false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            if (ct.IsCancellationRequested) return (null, false);
            logger.LogWarning("Gemini SSE connection error on model {Model} ({ExceptionType}).", model, ex.GetType().Name);
            return (null, true);
        }
    }

    private static bool IsTransientStatus(HttpStatusCode status) =>
        status is HttpStatusCode.TooManyRequests
            or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    private static string ExtractTextFromGeminiPayload(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return ExtractTextFromGeminiDocument(doc);
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private static string ExtractTextFromGeminiDocument(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            return string.Empty;

        if (!candidates[0].TryGetProperty("content", out var contentElement)
            || !contentElement.TryGetProperty("parts", out var parts)
            || parts.ValueKind != JsonValueKind.Array)
            return string.Empty;

        var textBuilder = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("thought", out var isThought) && isThought.ValueKind == JsonValueKind.True)
                continue;
            if (part.TryGetProperty("text", out var txt))
                textBuilder.Append(txt.GetString());
        }
        return textBuilder.ToString();
    }

    private static IReadOnlyList<string> BuildSuggestedActions(
        string question,
        IReadOnlyList<ChatbotBookCard> books,
        bool isReaderAuthenticated)
    {
        var list = new List<string>();
        var q = SmartSearchHelper.Normalize(question);
        if (q.Contains("muon") || q.Contains("gio")) list.Add("/me/cart");
        if (q.Contains("phieu") || q.Contains("han") || q.Contains("tra") || q.Contains("uy tin"))
            list.Add(isReaderAuthenticated ? "/me" : "/login");
        if (q.Contains("dat truoc") || q.Contains("cho")) list.Add("/me/reservations");
        if (q.Contains("phat") || q.Contains("tien")) list.Add("/me/fines");
        if (q.Contains("ho tro") || q.Contains("nhan vien")) list.Add("/support");
        if (q.Contains("blog") || q.Contains("thao luan") || q.Contains("dien dan") || q.Contains("review")) list.Add("/blog");
        if (books.Count == 0 && !list.Contains("/#catalog", StringComparer.OrdinalIgnoreCase))
            list.Add("/#catalog");
        return list.Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToList();
    }
}
